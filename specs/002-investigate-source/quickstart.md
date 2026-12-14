# Validation quickstart

Run these commands from the repository root after implementation creates the solution and projects.

```sh
dotnet --list-sdks
dotnet dev-certs https --trust
dotnet build CodeInvestigationAssistant.slnx
dotnet test CodeInvestigationAssistant.slnx
dotnet run --project src/CodeInvestigationAssistant --launch-profile scripted
```

Use the HTTPS loopback URL printed by the app. Automated tests use a scripted provider and test clock. For the local browser pass, use the `scripted` development profile and a synthetic fixture containing one line each marked `Fixture purpose:`, `Fixture flow:`, `Fixture business rules:` and `Fixture dependencies:`. Describe an absent dependency explicitly in the fixture. The scripted provider returns observed fixture excerpts and makes no network requests. For a live run, use the `https` profile with `AzureOpenAI__Endpoint` and `AzureOpenAI__Deployment` set and an authorized Azure CLI sign-in. Alternatively set `AZURE_OPENAI_API_KEY` in the launching process for a public Azure OpenAI resource endpoint. API-key mode takes precedence when the variable is set. Keep keys out of appsettings and shell history. The endpoint is the resource base URL and the deployment value is the name assigned to the deployed chat model.

| Scenario | Expected evidence |
| --- | --- |
| Upload individual files and ZIP; submit a rejected batch | Identical logical inventory and line ranges for equivalent inputs. Invalid text, unsafe entries, duplicates and cap violations leave the previous snapshot intact. |
| Open another browser profile; attempt access; then delete or expire the session | No cross-profile access, including upload, run, reconnect or export. A controlled clock verifies the idle deadline and that passive polling keeps its original expiry. Closing or restarting clears server-owned data. |
| Decline consent, then confirm and run | The scripted provider receives zero source calls before approval. The accepted run explains all four topics and identifies the missing dependency. A new snapshot requires confirmation. |
| Ask a follow-up, hit a limit and cancel a separate run | Visible statuses and corresponding actual activity. Truncation is disclosed and capacity recovers. The prior accepted result is still available. |
| Check findings with valid, invalid and ineligible evidence; download report | Valid findings remain traceable. Invalid citations and ineligible rules are excluded. The export matches the accepted result. |
| Review export usability with five reviewers | At least four can open the report and locate the cited source and stated limitation without assistance. |

Provider verification uses an owner-approved Azure deployment and synthetic source only until the production data-handling review is complete. Check identity, deployment capability, cancellation and safe failure behavior. Record executed commands, results and deferred checks in the feature's validation log.
