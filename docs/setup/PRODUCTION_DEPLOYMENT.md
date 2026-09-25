# TABLO Production Deployment

## Frontend
AWS Amplify

## Backend
AWS Lightsail Container Service

Service:
tablo-api

## Database
AWS Lightsail Managed PostgreSQL

Instance:
tablo-prod-db

Database:
dbtablo_prod

## Storage
Amazon S3

Bucket:
tablo-menu-images-906950728569-ap-south-1-an

## Logging
Amazon CloudWatch Logs

Log group:
/tablo/production/api

## Region
ap-south-1

## Migration strategy
Production migrations are applied manually.

## Health endpoints
/health/live
/health/ready
