# FindDoctor Deployment Guide

This guide explains how to deploy FindDoctor into a target cloud environment and how to run it locally for verification.

## 1. Local run command

From repository root:

```powershell
dotnet build .\src\FindDoctor.Web\FindDoctor.Web.csproj
dotnet run --project .\src\FindDoctor.Web\FindDoctor.Web.csproj
```

Default URL:
- http://localhost:5000

## 2. Deployment prerequisites

Required tools:
- .NET SDK 8.x
- Azure CLI (`az`)
- Azure subscription with permissions to create/update resources

Required Azure resources:
- Azure AI Search service and index (name: `doctors` by default)
- Azure OpenAI resource with model deployment (for example `gpt-4.1`)
- Azure Storage account + blob container + doctor JSON blob

## 3. Application configuration

The app reads configuration from [src/FindDoctor.Web/appsettings.json](src/FindDoctor.Web/appsettings.json) and environment variables.

Production recommendation:
- Keep non-secret values in app settings.
- Keep secrets in secure secret store (for example Key Vault) and inject as environment variables.

Minimum configuration keys:
- `Azure__Search__Endpoint`
- `Azure__Search__IndexName`
- `Azure__Search__AdminKey`
- `Azure__OpenAI__Endpoint`
- `Azure__OpenAI__ModelDeploymentName`
- `Azure__Storage__ConnectionString`
- `Azure__Storage__ContainerName`
- `Azure__Storage__BlobName`

## 4. Deployment option A: Azure App Service (recommended for this repo)

### Step 1: Publish app package locally

```powershell
dotnet publish .\src\FindDoctor.Web\FindDoctor.Web.csproj -c Release -o .\publish
```

### Step 2: Create Azure resources (example)

```powershell
az group create --name rg-finddoctor --location eastus
az appservice plan create --name asp-finddoctor --resource-group rg-finddoctor --sku B1 --is-linux
az webapp create --name <unique-webapp-name> --resource-group rg-finddoctor --plan asp-finddoctor --runtime "DOTNETCORE:8.0"
```

### Step 3: Configure app settings on Web App

```powershell
az webapp config appsettings set --resource-group rg-finddoctor --name <unique-webapp-name> --settings \
  Azure__Search__Endpoint="https://<search-name>.search.windows.net" \
  Azure__Search__IndexName="doctors" \
  Azure__Search__AdminKey="<search-admin-key>" \
  Azure__OpenAI__Endpoint="https://<openai-name>.cognitiveservices.azure.com" \
  Azure__OpenAI__ModelDeploymentName="gpt-4.1" \
  Azure__Storage__ConnectionString="<storage-connection-string>" \
  Azure__Storage__ContainerName="<container-name>" \
  Azure__Storage__BlobName="doctors.json"
```

### Step 4: Deploy published output

Create zip before deploy:

```powershell
Compress-Archive -Path .\publish\* -DestinationPath .\publish.zip -Force
```

```powershell
az webapp deploy --resource-group rg-finddoctor --name <unique-webapp-name> --src-path .\publish.zip --type zip
```

### Step 5: Verify deployment

```powershell
az webapp browse --resource-group rg-finddoctor --name <unique-webapp-name>
```

Check health endpoint:
- `https://<unique-webapp-name>.azurewebsites.net/health`

## 5. Deployment option B: Container-based deployment

Use this option if your environment standardizes on containers.

High-level steps:
1. Create Dockerfile for [src/FindDoctor.Web](src/FindDoctor.Web).
2. Build container image.
3. Push image to registry.
4. Deploy to your container platform (for example Azure Container Apps or AKS).
5. Set the same configuration keys as environment variables in container runtime.

## 6. Post-deployment behavior to expect

At startup, the application:
1. Ensures Azure Search index exists.
2. Tries to ingest provider data from blob.
3. Falls back to local sample file if blob access fails.

Current indexing behavior:
- Nested provider-location JSON is flattened to one index document per location.
- Geolocation is indexed in `GeoLocation` and used for radius pre-filtering.

Important:
- In production, configure blob permissions correctly so primary ingestion path succeeds.
- A startup 403 on blob indicates identity/secret/permission mismatch.

## 7. Operational checks

After deployment, verify:
- `/health` returns healthy response.
- `/api/chat` returns valid JSON for sample query.
- Location-based queries are pre-filtered to 50 miles and then sorted nearest first when coordinates are available.
- When no providers are within 50 miles, response message is:
- `No provider available near you. Modify the search and search again.`

Sample API test:

```powershell
$body = '{"query":"skin cancer doctors near 44035"}'
Invoke-RestMethod -Uri "https://<your-host>/api/chat" -Method POST -Body $body -ContentType "application/json"
```

## 8. Troubleshooting

Common issues:
- 403 blob access at startup:
- Validate storage connection string or managed identity RBAC.
- Search errors:
- Validate endpoint/key/index name and index schema.
- Unexpected stale/duplicate search results after schema migration:
- Rebuild the index once when moving from non-flattened documents to flattened location-level documents.
- OpenAI extraction errors:
- Validate endpoint and deployment name.
- App startup port conflicts (local):
- Stop existing dotnet process and rerun.

Useful code references:
- [src/FindDoctor.Web/Program.cs](src/FindDoctor.Web/Program.cs)
- [src/FindDoctor.Web/Utilities/DataIngestService.cs](src/FindDoctor.Web/Utilities/DataIngestService.cs)
- [src/FindDoctor.Web/Utilities/SearchIndexCreationService.cs](src/FindDoctor.Web/Utilities/SearchIndexCreationService.cs)
- [src/FindDoctor.Web/Services/AgentOrchestrator.cs](src/FindDoctor.Web/Services/AgentOrchestrator.cs)
- [src/FindDoctor.Web/Services/AzureSearchService.cs](src/FindDoctor.Web/Services/AzureSearchService.cs)
