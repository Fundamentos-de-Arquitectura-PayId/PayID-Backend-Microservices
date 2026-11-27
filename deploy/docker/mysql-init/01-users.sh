#!/bin/bash
# Crea el usuario de aplicación con permisos solo sobre las bases payid_* (una por microservicio).
set -e
mysql -uroot -p"$MYSQL_ROOT_PASSWORD" <<SQL
CREATE USER IF NOT EXISTS '${PAYID_DB_USER}'@'%' IDENTIFIED BY '${PAYID_DB_PASSWORD}';
GRANT ALL PRIVILEGES ON \`payid\_%\`.* TO '${PAYID_DB_USER}'@'%';
FLUSH PRIVILEGES;
SQL
