# Planned architecture

| Area | Direction |
| --- | --- |
| frontend/ | React, TypeScript, Vite and Material UI on Netlify. Vitest for component tests. |
| backend/ | .NET 10 Web API with Firebase Authentication token validation and server-side authorization. Dapper over Npgsql. xUnit for service tests. |
| database/ | PostgreSQL with versioned Liquibase changesets. Follow the [stored procedure and history conventions](database.md). |
| infrastructure/ | Terraform for one AWS EC2 ARM64 instance. Docker Compose runs Nginx, the API and PostgreSQL. ECR stores images. S3 stores backups. |
| tests/ | Cross-service integration tests and Playwright journeys. |

Use a dedicated reporting schema on the existing PostgreSQL instance. Expose reporting views, materialised views and dashboard aggregates through PascalCase fetch routines such as `PolicyRegisterReport_f`. Keep business definitions in .NET services. Use existing events, field audits and archives for investigation and historical reporting. User activity and access auditing are deferred.

Plan GitHub Actions releases with OIDC and short-lived AWS credentials scoped to the repository and approved environment. Verify ARM64 images and rehearse restores before hosting. Estimate compute, EBS, IPv4, transfer, image retention and backups together. No resources have been provisioned.
