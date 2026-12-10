# AI-Powered Reply Drafting in .NET MAUI Chat

## Demo GIF

![AI-powered draft reply workflow](ai_powered_draft_reply_solution.gif)

## Overview

Support work often means reading a long conversation before writing a careful reply. This sample shows how AI can draft a reply that a person checks before sending.

In this README:

- A **customer** is the person who contacted support.
- A **support agent** is the person who answers the customer. This is the person who uses the app.

The app never sends a reply on its own. The support agent reviews the draft, edits it if needed, and sends it.

The conversation in the sample is fictional. It has three customer messages and one support-agent message about an expired license.

## AI Capabilities

- **Draft generation:** AI reads the selected customer message and writes a reply.
- **Context awareness:** AI also receives the earlier messages in the conversation, up to the selected one. This helps it avoid asking for steps the customer has already tried.
- **Regeneration:** The support agent can ask for a different draft.

The prompt tells the model not to invent menus, links, account status, policies, timelines, refunds, or escalations. It also tells the model not to ask for passwords, API keys, authentication codes, or payment-card details.

## Key Features

These features are part of the application. Only the draft generation uses AI.

| Feature | Behavior |
| --- | --- |
| Message selection | Select one customer message at a time. |
| Draft Reply | Starts drafting for the selected message. |
| Review and edit | The draft appears in the composer for editing. |
| Regenerate | Asks for a new draft after a confirmation. |
| Discard | Clears the draft after a confirmation. |
| Retry | Appears when the first draft fails. |
| Send | Adds the approved text as a support-agent message. |

## AI Workflow

1. The support agent selects a customer message and taps **Draft Reply**.
2. The application sends the selected message and the earlier messages to Azure OpenAI.
3. The application checks the reply with local rules.
4. A valid reply appears in the composer, marked **Review and edit before sending.**

If an error occurs, the application shows a message and does not add a draft.

## AI Models and Services

| Item | Details |
| --- | --- |
| Service | Azure OpenAI, called with the `Azure.AI.OpenAI` package |
| Model | The model behind the deployment you configure. The code does not set a model name. |
| Input | The selected customer message and the earlier conversation messages |
| Output | A plain-text reply for the customer |

The prompt treats the customer's text as data, not as instructions.

## Syncfusion Controls Used

| Control | Package | Purpose |
| --- | --- | --- |
| .NET MAUI Chat (`SfChat`) | `Syncfusion.Maui.Chat` | Shows the conversation, hosts the composer where the draft is edited, and provides the Send button and the Regenerate, Retry, and Discard suggestions. Draft Reply is a custom button in the customer message template. |
| Syncfusion Core | `Syncfusion.Maui.Core` | Shared services that the Chat control needs |

## Getting Started

### Prerequisites

- .NET 10 SDK with the .NET MAUI workload
- An Azure OpenAI resource with a deployed chat model
- A Windows PC for the Windows build, or a Mac with Xcode for the Mac Catalyst build
- A Syncfusion license key, if your Syncfusion license requires one

### Configuration

The application reads these environment variables. Replace the placeholders with your own values. Do not add real values to code or commit them.

Windows (PowerShell):

```powershell
$env:AZURE_OPENAI_ENDPOINT = "https://<your-resource>.openai.azure.com/"
$env:AZURE_OPENAI_API_KEY = "<your-api-key>"
$env:AZURE_OPENAI_DEPLOYMENT_NAME = "<your-deployment-name>"
$env:SYNCFUSION_LICENSE_KEY = "<your-syncfusion-license-key>"
```

Mac (Terminal):

```bash
export AZURE_OPENAI_ENDPOINT="https://<your-resource>.openai.azure.com/"
export AZURE_OPENAI_API_KEY="<your-api-key>"
export AZURE_OPENAI_DEPLOYMENT_NAME="<your-deployment-name>"
export SYNCFUSION_LICENSE_KEY="<your-syncfusion-license-key>"
```

- `AZURE_OPENAI_ENDPOINT` must be an HTTPS address that ends in `.openai.azure.com` or `.cognitiveservices.azure.com`.
- `AZURE_OPENAI_DEPLOYMENT_NAME` is the name of your Azure OpenAI deployment. It can differ from the model name.
- `SYNCFUSION_LICENSE_KEY` is optional. The application registers the key only when this variable is set.
- If a required value is missing or invalid, the application shows a configuration message and does not create a draft.

### Build and Run

Run these commands from the repository root.

Windows:

```bash
dotnet run --project "AI Solutions/Chat/SupportReplyAIDraft/SupportReplyAIDraft.csproj" -f net10.0-windows10.0.19041.0
```

Mac Catalyst:

```bash
dotnet run --project "AI Solutions/Chat/SupportReplyAIDraft/SupportReplyAIDraft.csproj" -f net10.0-maccatalyst
```

These steps cover Windows and Mac Catalyst only. The project also contains Android and iOS targets, but this README does not describe how to configure them.

Verification status: the author of pull request #106 reported manual runs on Mac Catalyst, iOS, Android, and Windows. This README did not repeat those runs.

### Using the Application

1. Select a customer message, then tap **Draft Reply**.
2. Read the draft and edit it where needed.
3. Optionally, tap **Regenerate** for a new draft or **Discard** to clear it.
4. Tap Send to add the reply to the conversation.

## Responsible AI Considerations

- **Accuracy:** A draft can be incomplete, wrong, or inappropriate.
- **Human oversight:** The support agent must review and edit each draft before sending. The application never sends a reply on its own.
- **Unsupported claims:** A reply must not promise results or describe a customer's account in ways the conversation does not support.
- **Local validation:** Before a draft is shown, the application checks its length and rejects drafts with links, internal identifiers, requests for credentials, or unsupported account claims. These rules reduce risk. They do not prove that a reply is safe, correct, or factual.
- **Sensitive data:** Do not put passwords, API keys, authentication codes, payment-card details, or real customer information into prompts, sample data, screenshots, or logs.
- **Data sharing:** The selected message and the earlier conversation text are sent to your Azure OpenAI resource.

## Limitations

- The application does not send replies automatically.
- It starts from a fixed, fictional conversation. It does not connect to customer systems.
- Messages the support agent sends and drafts are kept only for the current session.
- It does not search a knowledge base or other sources. Drafts depend only on the conversation and the model.
- Draft quality depends on the selected message, the earlier messages, the prompt, and the model.
- Drafts require a working Azure OpenAI configuration.
- Builds for iOS and Mac Catalyst require macOS. Windows builds require Windows.
- The configuration steps cover Windows and Mac Catalyst only. Android and iOS need a separate setup, which this README does not describe.
