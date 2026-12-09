# AI-Powered Reply Drafting in .NET MAUI Chat

## Demo GIF

https://github.com/user-attachments/assets/0eeb3e38-26df-45e8-b38c-ad3a39e1231f

## Overview

Support agents answer many messages every day. Reading a long conversation and writing a careful reply takes time. Agents must also avoid repeating steps the customer has already tried.

This AI solution helps agents write replies faster. The application shows a conversation between a customer and a support agent. The agent selects a customer message and asks AI for a draft. The agent then reviews, edits, and decides whether to send it.

**AI never sends a reply automatically.** Every reply is sent by the agent.

Benefits for support agents:

- A starting point instead of a blank text box
- Drafts that consider earlier troubleshooting
- Full control over the final wording

The sample conversation is fictional. It has three customer messages and one agent message about an expired-license warning.

## AI Capabilities

These features use AI:

- **Draft generation:** AI reads the selected customer message and writes a reply.
- **Context awareness:** AI also receives every earlier message in the conversation, up to the selected one. It uses them to avoid repeating completed steps and to separate confirmed facts from assumptions.
- **Regeneration:** The agent can ask for a different draft.

The AI is instructed not to invent menus, links, account status, policies, timelines, refunds, or escalations. It is also told not to ask for passwords, API keys, authentication codes, or payment-card details.

## Key Features

These features are part of the application and do not use AI:

| Feature | Behavior |
| --- | --- |
| Message selection | Only customer messages can be selected, one at a time. Tap the selected message again to clear it. |
| Review and edit | The draft appears in the chat composer, where the agent can change it. |
| Regenerate | Replaces the draft after a confirmation. If regeneration fails, the previous draft is kept. |
| Discard | Clears the draft and selection after a confirmation. |
| Retry | Appears when the first draft fails. |
| Manual send | The chat Send button adds the approved reply as a support-agent message. |
| Local validation | Each generated draft is checked before it is shown (see Responsible AI Considerations). |

## AI Workflow

1. The agent selects a customer message and taps **Draft Reply**.
2. The application sends the selected message and earlier messages to Azure OpenAI.
3. Local validation checks the reply.
4. A valid reply is placed in the composer for the agent to review.

If an error occurs, the application shows a message and sends nothing.

## AI Models and Services

| Item | Details |
| --- | --- |
| Service | Azure OpenAI, called with the `Azure.AI.OpenAI` package |
| Model | The model behind the Azure OpenAI deployment you configure. The code does not fix a model name. |
| Input | The selected customer message and earlier conversation messages |
| Output | A plain-text, customer-facing reply |

The prompt treats customer text as untrusted data.

## Syncfusion Controls Used

| Control | Package | Purpose |
| --- | --- | --- |
| .NET MAUI Chat (`SfChat`) | `Syncfusion.Maui.Chat` | Shows the conversation with custom message templates, hosts the composer where the draft is edited, and provides the Send button and the Draft Reply, Regenerate, and Discard suggestions |
| Syncfusion Core | `Syncfusion.Maui.Core` | Shared Syncfusion services required by the controls |

## Getting Started

### Prerequisites

- .NET 10 SDK
- .NET MAUI workload
- An Azure OpenAI resource with a deployed chat model
- Syncfusion license key. The `Syncfusion.Maui.Chat` package needs a valid license. Without one, a license message may appear. You can get a key from a Syncfusion license or trial account.
- For iOS and Mac Catalyst: a Mac with Xcode

Target frameworks: `net10.0-android` on all systems, `net10.0-windows10.0.19041.0` on Windows, and `net10.0-ios` and `net10.0-maccatalyst` on macOS.

Check your tools:

```bash
dotnet --version
dotnet workload list
```

### Configuration

Set these environment variables before you start the application. Use your own values. Never commit them.

```bash
export AZURE_OPENAI_ENDPOINT="https://YOUR-RESOURCE.openai.azure.com/"
export AZURE_OPENAI_API_KEY="YOUR-AZURE-OPENAI-API-KEY"
export AZURE_OPENAI_DEPLOYMENT_NAME="YOUR-DEPLOYMENT-NAME"
export SYNCFUSION_LICENSE_KEY="YOUR-SYNCFUSION-LICENSE-KEY"
```

On Windows PowerShell, use `$env:NAME = "value"` instead of `export`.

- The deployment name must match the name of your Azure OpenAI deployment. It can differ from the model name.
- The endpoint must be an HTTPS Azure OpenAI address that ends in `.openai.azure.com` or `.cognitiveservices.azure.com`.
- If a required Azure value is missing or invalid, the application shows a configuration message. It does not create or send a reply.
- `SYNCFUSION_LICENSE_KEY` is optional for the code to run. The application registers the key only when the variable is set.

### Build and Run

Run these commands from the repository root. Choose the target framework for your platform.

```bash
dotnet run --project "AI Solutions/Chat/SupportReplyAIDraft/SupportReplyAIDraft.csproj" -f net10.0-maccatalyst
```

Other values for `-f` are `net10.0-windows10.0.19041.0`, `net10.0-android`, and `net10.0-ios`.

### Using the Application

1. Tap a customer message, then tap **Draft Reply**.
2. Read the draft and edit it where needed.
3. Optionally select **Regenerate** or **Discard**.
4. Press Send to add the reply to the conversation.

## Responsible AI Considerations

- **Accuracy:** Drafts may be incomplete, inaccurate, or inappropriate.
- **Human oversight:** The agent must review and edit every draft. Human approval is always required before sending, and the application never sends on its own.
- **Unsupported claims:** Replies must not make promises or statements about a customer's account that the conversation does not support.
- **Validation:** Before a draft is shown, the application checks that it is not empty, is no longer than 1,000 characters, and does not contain unsupported links, internal source identifiers, requests for sensitive credentials, or unsupported account or verification claims. These checks reduce risk but do not prove that a reply is safe, correct, or factual.
- **Sensitive data:** Do not put passwords, API keys, authentication codes, payment-card details, or real customer information into prompts, sample data, screenshots, or logs.
- **Data sharing:** The selected message and earlier conversation text are sent to your Azure OpenAI resource.

## Limitations

- The application does not send replies automatically.
- It uses a fixed, fictional conversation and does not connect to production customer systems.
- Conversations and drafts are not stored between sessions.
- It does not use a knowledge base, document search, or other external sources. Drafts rely only on the conversation and the model.
- Draft quality depends on the selected message, the earlier messages, the prompt, and the configured model.
- A working Azure OpenAI configuration is required to create drafts.
- Validation uses fixed local rules and cannot detect every problem.
- iOS and Mac Catalyst builds require macOS. Windows builds require Windows.
