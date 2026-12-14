# Code Investigation Assistant

A local .NET 10 Blazor application for investigating related source files. Upload UTF-8 files or a ZIP, ask questions, review findings against the versioned engineering standards, and export a Markdown report with file and line citations.

## Run locally

Install the .NET 10 SDK. From the repository root, use the scripted fixture profile to verify the workflow without Azure credentials.

```sh
dotnet dev-certs https --trust
dotnet run --project src/CodeInvestigationAssistant --launch-profile scripted
```

Open the HTTPS loopback URL printed by the app. Scripted mode uses labeled synthetic fixtures and does not interpret arbitrary source files.

For live analysis, use the `https` profile. Set `AzureOpenAI__Endpoint` to the Azure OpenAI resource base URL and `AzureOpenAI__Deployment` to the deployed chat model's deployment name. Authenticate with an authorized Azure CLI sign-in or provide the key in the launching process through `AZURE_OPENAI_API_KEY`. The development-only `appsettings.Local.json` can hold endpoint and deployment settings and is excluded from Git.

## What to demonstrate

1. Create an investigation and upload related files. Each browser session owns its investigations.
2. Confirm source sharing for the snapshot before live analysis. Inspect the tool activity and follow the evidence references.
3. Ask an overview question and a standards question. Review the rule IDs, severity and limitations.
4. Download the Markdown report. Delete the local session when you finish.

## Verification and documentation

```sh
dotnet build CodeInvestigationAssistant.slnx
dotnet test CodeInvestigationAssistant.slnx
```

- [Submission write-up](docs/submission.md)
- [Feature specification](specs/002-investigate-source/spec.md)
- [Validation quickstart](specs/002-investigate-source/quickstart.md)
- [Validation evidence](specs/002-investigate-source/validation.md)
- [Standards guide](standards/README.md)
