namespace RigPulse.Api.Ai;

// The settings for the Azure model. Terraform will fill them in.
// Example: AI__Azure__Endpoint in Azure becomes AI:Azure:Endpoint here.
public class AzureAiOptions
{
    public string Endpoint { get; set; } = "";         // The address of your AI account.
    public string Deployment { get; set; } = "chat";   // The name you gave the model in ai.tf.
    public string ClientId { get; set; } = "";         // Which identity to use.
}