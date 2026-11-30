// Infraestructura de PayID en Azure (ver docs/despliegue-azure.md).
// Azure Container Apps (en VNet) + ACR + MySQL Flexible Server + Kafka + Azure Cache for Redis + Key Vault.
// Kafka: por defecto un broker propio como Container App (messaging = 'container'); opcionalmente Event Hubs.
// Los secretos nunca se versionan: llegan como parámetros seguros desde GitHub Actions y se guardan en Key Vault.
targetScope = 'resourceGroup'

@description('Región de los recursos.')
param location string = resourceGroup().location

@description('Prefijo corto (3-10 caracteres alfanuméricos en minúscula) para nombrar los recursos.')
@minLength(3)
@maxLength(10)
param prefix string = 'payid'

@description('Etiqueta de imagen a desplegar (normalmente el SHA del commit).')
param imageTag string = 'latest'

@description('false en el primer paso del pipeline: crea la infraestructura y el ACR antes de que existan las imágenes.')
param deployApps bool = true

@description('flexible: Azure Database for MySQL Flexible Server. container: MySQL 8 como Container App interna (sin persistencia; para suscripciones que no pueden crear MySQL Flexible, como algunas Azure for Students).')
@allowed([ 'flexible', 'container' ])
param database string = 'flexible'

@description('Región de MySQL Flexible Server. Algunas suscripciones (p. ej. Azure for Students) no pueden crear MySQL en todas las regiones permitidas.')
param mysqlLocation string = location

@description('Usuario administrador de MySQL Flexible Server.')
param mysqlAdminLogin string = 'payidadmin'

@secure()
@description('Contraseña del administrador de MySQL (secreto de GitHub MYSQL_ADMIN_PASSWORD).')
param mysqlAdminPassword string

@secure()
@description('Secreto de firma JWT, mínimo 32 caracteres (secreto de GitHub JWT_SECRET).')
param jwtSecret string

@description('container: broker Kafka propio en Container Apps (barato, para demo/evaluación). eventhubs: Azure Event Hubs con endpoint Kafka.')
@allowed([ 'container', 'eventhubs' ])
param messaging string = 'container'

@description('Solo con messaging = eventhubs. Standard admite 10 event hubs por namespace y PayID usa más tópicos, por eso se usa Premium.')
@allowed([ 'Standard', 'Premium' ])
param eventHubsSku string = 'Premium'

@description('Imagen del broker Kafka (se importa al ACR antes de desplegar las apps; ver docs/despliegue-azure.md).')
param kafkaImage string = 'apache/kafka:3.8.1'

@description('vCPU por microservicio.')
param appCpu string = '0.25'

@description('Memoria por microservicio (debe corresponder a appCpu: 0.25 → 0.5Gi, 0.5 → 1Gi).')
param appMemory string = '0.5Gi'

var suffix = uniqueString(resourceGroup().id)
var useEventHubs = messaging == 'eventhubs'
var useFlexibleMySql = database == 'flexible'
var services = [
  { name: 'identity', project: 'Identity' }
  { name: 'users', project: 'Users' }
  { name: 'security', project: 'Security' }
  { name: 'documents', project: 'Documents' }
  { name: 'payments', project: 'Payments' }
  { name: 'notifications', project: 'Notifications' }
  { name: 'compliance', project: 'Compliance' }
  { name: 'academic', project: 'Academic' }
  { name: 'audit', project: 'Audit' }
]
var roles = {
  acrPull: '7f951dda-4ed3-4680-a7ca-43fe172d538d'
  keyVaultSecretsUser: '4633458b-17de-408a-b874-0445c86b69e6'
}

// ---------- Identidad administrada usada por las Container Apps ----------
resource appIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${prefix}-apps-id'
  location: location
}

// ---------- Observabilidad ----------
resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: '${prefix}-logs-${suffix}'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

// ---------- Registro de contenedores ----------
resource acr 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: '${prefix}acr${suffix}'
  location: location
  sku: { name: 'Basic' }
  properties: { adminUserEnabled: false }
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(acr.id, appIdentity.id, roles.acrPull)
  scope: acr
  properties: {
    principalId: appIdentity.properties.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.acrPull)
  }
}

// ---------- MySQL: una base de datos por microservicio ----------
resource mysql 'Microsoft.DBforMySQL/flexibleServers@2023-12-30' = if (useFlexibleMySql) {
  name: '${prefix}-mysql-${suffix}'
  location: mysqlLocation
  sku: { name: 'Standard_B1ms', tier: 'Burstable' }
  properties: {
    version: '8.0.21'
    administratorLogin: mysqlAdminLogin
    administratorLoginPassword: mysqlAdminPassword
    storage: { storageSizeGB: 20, autoGrow: 'Enabled' }
    backup: { backupRetentionDays: 7, geoRedundantBackup: 'Disabled' }
    highAvailability: { mode: 'Disabled' }
  }
}

// Permite el acceso desde servicios de Azure (Container Apps sin VNet). Para producción: VNet + endpoint privado.
resource mysqlAzureAccess 'Microsoft.DBforMySQL/flexibleServers/firewallRules@2023-12-30' = if (useFlexibleMySql) {
  parent: mysql
  name: 'AllowAzureServices'
  properties: { startIpAddress: '0.0.0.0', endIpAddress: '0.0.0.0' }
}

resource databases 'Microsoft.DBforMySQL/flexibleServers/databases@2023-12-30' = [for svc in services: if (useFlexibleMySql) {
  parent: mysql
  name: 'payid_${svc.name}'
  properties: { charset: 'utf8mb4', collation: 'utf8mb4_0900_ai_ci' }
}]

// ---------- Red virtual: necesaria para el ingreso TCP interno del broker Kafka ----------
resource vnet 'Microsoft.Network/virtualNetworks@2024-01-01' = {
  name: '${prefix}-vnet'
  location: location
  properties: {
    addressSpace: { addressPrefixes: [ '10.40.0.0/16' ] }
    subnets: [
      {
        name: 'container-apps'
        properties: {
          addressPrefix: '10.40.0.0/23'
          delegations: [ { name: 'aca', properties: { serviceName: 'Microsoft.App/environments' } } ]
        }
      }
    ]
  }
}

// ---------- Event Hubs con endpoint Kafka (opcional) ----------
resource eventHubs 'Microsoft.EventHub/namespaces@2024-01-01' = if (useEventHubs) {
  name: '${prefix}-events-${suffix}'
  location: location
  sku: { name: eventHubsSku, tier: eventHubsSku, capacity: 1 }
  properties: { kafkaEnabled: true, minimumTlsVersion: '1.2' }
}

resource eventHubsAuth 'Microsoft.EventHub/namespaces/authorizationRules@2024-01-01' = if (useEventHubs) {
  parent: eventHubs
  name: 'payid-services'
  properties: { rights: [ 'Listen', 'Send', 'Manage' ] }
}

// ---------- Redis (refresh tokens y caché distribuida) ----------
resource redis 'Microsoft.Cache/redis@2024-03-01' = {
  name: '${prefix}-redis-${suffix}'
  location: location
  properties: {
    sku: { name: 'Basic', family: 'C', capacity: 0 }
    enableNonSslPort: false
    minimumTlsVersion: '1.2'
  }
}

// ---------- Key Vault con todos los secretos de ejecución ----------
resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: '${prefix}-kv-${take(suffix, 10)}'
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
  }
}

resource vaultReader 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(vault.id, appIdentity.id, roles.keyVaultSecretsUser)
  scope: vault
  properties: {
    principalId: appIdentity.properties.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roles.keyVaultSecretsUser)
  }
}

resource mysqlRootKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!useFlexibleMySql) {
  parent: vault
  name: 'mysql-root-password'
  properties: { value: mysqlAdminPassword }
}

resource jwtSecretKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: 'jwt-secret'
  properties: { value: jwtSecret }
}

resource kafkaSecretKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (useEventHubs) {
  parent: vault
  name: 'kafka-connection'
  properties: { value: eventHubsAuth.listKeys().primaryConnectionString }
}

resource redisSecretKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: 'redis-connection'
  properties: { value: '${redis.properties.hostName}:${redis.properties.sslPort},password=${redis.listKeys().primaryKey},ssl=True,abortConnect=False' }
}

resource dbSecretsKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = [for svc in services: {
  parent: vault
  name: 'db-${svc.name}'
  properties: {
    value: useFlexibleMySql
      ? 'Server=${mysql!.properties.fullyQualifiedDomainName};Port=3306;Database=payid_${svc.name};User=${mysqlAdminLogin};Password=${mysqlAdminPassword};SslMode=Required'
      : 'Server=mysql;Port=3306;Database=payid_${svc.name};User=root;Password=${mysqlAdminPassword};SslMode=Preferred;AllowPublicKeyRetrieval=True'
  }
}]

// ---------- Container Apps ----------
resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: '${prefix}-env'
  location: location
  properties: {
    vnetConfiguration: { internal: false, infrastructureSubnetId: vnet.properties.subnets[0].id }
    workloadProfiles: [ { name: 'Consumption', workloadProfileType: 'Consumption' } ]
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

var baseSecrets = [
  { name: 'jwt-secret', keyVaultUrl: jwtSecretKv.properties.secretUri, identity: appIdentity.id }
  { name: 'redis-connection', keyVaultUrl: redisSecretKv.properties.secretUri, identity: appIdentity.id }
]
var commonSecrets = useEventHubs
  ? concat(baseSecrets, [ { name: 'kafka-connection', keyVaultUrl: kafkaSecretKv!.properties.secretUri, identity: appIdentity.id } ])
  : baseSecrets
var baseEnv = [
  { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
  { name: 'JwtSettings__Secret', secretRef: 'jwt-secret' }
  { name: 'ConnectionStrings__Redis', secretRef: 'redis-connection' }
]
var kafkaEnv = useEventHubs
  ? [
      { name: 'Kafka__BootstrapServers', value: '${eventHubs!.name}.servicebus.windows.net:9093' }
      { name: 'Kafka__SecurityProtocol', value: 'SaslSsl' }
      { name: 'Kafka__SaslMechanism', value: 'Plain' }
      { name: 'Kafka__SaslUsername', value: '$ConnectionString' }
      { name: 'Kafka__SaslPassword', secretRef: 'kafka-connection' }
    ]
  : [
      // Dentro del entorno, la app "kafka" se alcanza por su nombre en el puerto TCP expuesto.
      { name: 'Kafka__BootstrapServers', value: 'kafka:9092' }
    ]
var commonEnv = concat(baseEnv, kafkaEnv)

// ---------- Broker Kafka propio (KRaft, un nodo, sin persistencia: suficiente para demo/evaluación) ----------
resource kafka 'Microsoft.App/containerApps@2024-03-01' = if (deployApps && !useEventHubs) {
  name: 'kafka'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${appIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: { external: false, transport: 'tcp', targetPort: 9092, exposedPort: 9092 }
      registries: [ { server: acr.properties.loginServer, identity: appIdentity.id } ]
    }
    template: {
      containers: [
        {
          name: 'kafka'
          image: '${acr.properties.loginServer}/${kafkaImage}'
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            { name: 'KAFKA_NODE_ID', value: '1' }
            { name: 'KAFKA_PROCESS_ROLES', value: 'broker,controller' }
            { name: 'KAFKA_LISTENERS', value: 'PLAINTEXT://:9092,CONTROLLER://:9093' }
            { name: 'KAFKA_ADVERTISED_LISTENERS', value: 'PLAINTEXT://kafka:9092' }
            { name: 'KAFKA_LISTENER_SECURITY_PROTOCOL_MAP', value: 'PLAINTEXT:PLAINTEXT,CONTROLLER:PLAINTEXT' }
            { name: 'KAFKA_CONTROLLER_LISTENER_NAMES', value: 'CONTROLLER' }
            { name: 'KAFKA_CONTROLLER_QUORUM_VOTERS', value: '1@localhost:9093' }
            { name: 'KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR', value: '1' }
            { name: 'KAFKA_TRANSACTION_STATE_LOG_REPLICATION_FACTOR', value: '1' }
            { name: 'KAFKA_TRANSACTION_STATE_LOG_MIN_ISR', value: '1' }
            { name: 'KAFKA_AUTO_CREATE_TOPICS_ENABLE', value: 'true' }
            { name: 'KAFKA_HEAP_OPTS', value: '-Xms384m -Xmx384m' }
          ]
        }
      ]
      // Un solo broker: exactamente una réplica.
      scale: { minReplicas: 1, maxReplicas: 1 }
    }
  }
  dependsOn: [ acrPull ]
}

// ---------- MySQL como Container App (solo con database = 'container') ----------
resource mysqlApp 'Microsoft.App/containerApps@2024-03-01' = if (deployApps && !useFlexibleMySql) {
  name: 'mysql'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${appIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: { external: false, transport: 'tcp', targetPort: 3306, exposedPort: 3306 }
      registries: [ { server: acr.properties.loginServer, identity: appIdentity.id } ]
      secrets: [ { name: 'mysql-root-password', keyVaultUrl: mysqlRootKv!.properties.secretUri, identity: appIdentity.id } ]
    }
    template: {
      containers: [
        {
          name: 'mysql'
          image: '${acr.properties.loginServer}/library/mysql:8.0'
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [ { name: 'MYSQL_ROOT_PASSWORD', secretRef: 'mysql-root-password' } ]
        }
      ]
      scale: { minReplicas: 1, maxReplicas: 1 }
    }
  }
  dependsOn: [ acrPull, vaultReader ]
}

resource serviceApps 'Microsoft.App/containerApps@2024-03-01' = [for (svc, i) in services: if (deployApps) {
  name: '${svc.name}-service'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${appIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      // Ingreso interno: solo el API Gateway es público.
      ingress: { external: false, targetPort: 8080, transport: 'http' }
      registries: [ { server: acr.properties.loginServer, identity: appIdentity.id } ]
      secrets: concat(commonSecrets, [
        { name: 'db-connection', keyVaultUrl: dbSecretsKv[i].properties.secretUri, identity: appIdentity.id }
      ])
    }
    template: {
      containers: [
        {
          name: svc.name
          image: '${acr.properties.loginServer}/payid-${svc.name}:${imageTag}'
          resources: { cpu: json(appCpu), memory: appMemory }
          env: concat(commonEnv, [
            { name: 'Kafka__GroupId', value: 'payid-${svc.name}' }
            { name: 'ConnectionStrings__DefaultConnection', secretRef: 'db-connection' }
          ])
          probes: [
            { type: 'Liveness', httpGet: { path: '/health', port: 8080 }, initialDelaySeconds: 20, periodSeconds: 30 }
          ]
        }
      ]
      // Mínimo 1 réplica: cada servicio consume tópicos de Kafka en segundo plano.
      scale: { minReplicas: 1, maxReplicas: 3 }
    }
  }
  dependsOn: [ acrPull, vaultReader, databases, mysqlAzureAccess, kafka, mysqlApp ]
}]

resource gateway 'Microsoft.App/containerApps@2024-03-01' = if (deployApps) {
  name: 'api-gateway'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${appIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: { external: true, targetPort: 8080, transport: 'http', allowInsecure: false }
      registries: [ { server: acr.properties.loginServer, identity: appIdentity.id } ]
    }
    template: {
      containers: [
        {
          name: 'gateway'
          image: '${acr.properties.loginServer}/payid-gateway:${imageTag}'
          resources: { cpu: json(appCpu), memory: appMemory }
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
            // Dentro del entorno de Container Apps los servicios internos se alcanzan por nombre en el puerto 80.
            { name: 'Gateway__DownstreamPort', value: '80' }
          ]
        }
      ]
      scale: { minReplicas: 1, maxReplicas: 3 }
    }
  }
  dependsOn: [ acrPull, serviceApps ]
}

output acrName string = acr.name
output acrLoginServer string = acr.properties.loginServer
output gatewayUrl string = deployApps ? 'https://${gateway!.properties.configuration.ingress.fqdn}' : ''
output keyVaultName string = vault.name
