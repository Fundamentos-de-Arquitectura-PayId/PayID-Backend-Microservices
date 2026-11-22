// Infraestructura de PayID en Azure (ver docs/despliegue-azure.md).
// Azure Container Apps + ACR + MySQL Flexible Server + Event Hubs (Kafka) + Azure Cache for Redis + Key Vault.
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

@description('Usuario administrador de MySQL Flexible Server.')
param mysqlAdminLogin string = 'payidadmin'

@secure()
@description('Contraseña del administrador de MySQL (secreto de GitHub MYSQL_ADMIN_PASSWORD).')
param mysqlAdminPassword string

@secure()
@description('Secreto de firma JWT, mínimo 32 caracteres (secreto de GitHub JWT_SECRET).')
param jwtSecret string

@description('Event Hubs Standard admite 10 event hubs por namespace; PayID usa 17 tópicos, por eso el valor por defecto es Premium.')
@allowed([ 'Standard', 'Premium' ])
param eventHubsSku string = 'Premium'

var suffix = uniqueString(resourceGroup().id)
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
resource mysql 'Microsoft.DBforMySQL/flexibleServers@2023-12-30' = {
  name: '${prefix}-mysql-${suffix}'
  location: location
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
resource mysqlAzureAccess 'Microsoft.DBforMySQL/flexibleServers/firewallRules@2023-12-30' = {
  parent: mysql
  name: 'AllowAzureServices'
  properties: { startIpAddress: '0.0.0.0', endIpAddress: '0.0.0.0' }
}

resource databases 'Microsoft.DBforMySQL/flexibleServers/databases@2023-12-30' = [for svc in services: {
  parent: mysql
  name: 'payid_${svc.name}'
  properties: { charset: 'utf8mb4', collation: 'utf8mb4_0900_ai_ci' }
}]

// ---------- Event Hubs con endpoint Kafka ----------
resource eventHubs 'Microsoft.EventHub/namespaces@2024-01-01' = {
  name: '${prefix}-events-${suffix}'
  location: location
  sku: { name: eventHubsSku, tier: eventHubsSku, capacity: 1 }
  properties: { kafkaEnabled: true, minimumTlsVersion: '1.2' }
}

resource eventHubsAuth 'Microsoft.EventHub/namespaces/authorizationRules@2024-01-01' = {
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

resource jwtSecretKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: 'jwt-secret'
  properties: { value: jwtSecret }
}

resource kafkaSecretKv 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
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
    value: 'Server=${mysql.properties.fullyQualifiedDomainName};Port=3306;Database=payid_${svc.name};User=${mysqlAdminLogin};Password=${mysqlAdminPassword};SslMode=Required'
  }
}]

// ---------- Container Apps ----------
resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: '${prefix}-env'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

var commonSecrets = [
  { name: 'jwt-secret', keyVaultUrl: jwtSecretKv.properties.secretUri, identity: appIdentity.id }
  { name: 'kafka-connection', keyVaultUrl: kafkaSecretKv.properties.secretUri, identity: appIdentity.id }
  { name: 'redis-connection', keyVaultUrl: redisSecretKv.properties.secretUri, identity: appIdentity.id }
]
var commonEnv = [
  { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
  { name: 'JwtSettings__Secret', secretRef: 'jwt-secret' }
  { name: 'Kafka__BootstrapServers', value: '${eventHubs.name}.servicebus.windows.net:9093' }
  { name: 'Kafka__SecurityProtocol', value: 'SaslSsl' }
  { name: 'Kafka__SaslMechanism', value: 'Plain' }
  { name: 'Kafka__SaslUsername', value: '$ConnectionString' }
  { name: 'Kafka__SaslPassword', secretRef: 'kafka-connection' }
  { name: 'ConnectionStrings__Redis', secretRef: 'redis-connection' }
]

resource serviceApps 'Microsoft.App/containerApps@2024-03-01' = [for (svc, i) in services: if (deployApps) {
  name: '${svc.name}-service'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${appIdentity.id}': {} }
  }
  properties: {
    managedEnvironmentId: environment.id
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
          resources: { cpu: json('0.5'), memory: '1Gi' }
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
  dependsOn: [ acrPull, vaultReader, databases, mysqlAzureAccess ]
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
          resources: { cpu: json('0.5'), memory: '1Gi' }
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
