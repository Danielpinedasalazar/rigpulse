# The account that GitHub will use in Azure. It has no password.
resource "azurerm_user_assigned_identity" "github" {
  name                = "${var.prefix}-github"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
}

# The rule: who can use that account.
resource "azurerm_federated_identity_credential" "github_main" {
  name                      = "github-main"
  user_assigned_identity_id = azurerm_user_assigned_identity.github.id

  # issuer = who confirms the identity. We only trust GitHub Actions.
  issuer = "https://token.actions.githubusercontent.com"

  # audience = who the token is for: Azure's login service.
  audience = ["api://AzureADTokenExchange"]

  # subject = exactly who can enter: your repo, only from the main branch.
  # Any other repo or branch is refused.
  subject = "${var.github_subject}:ref:refs/heads/main"
}

# What the account can do, and where.
resource "azurerm_role_assignment" "github" {
  # scope = where. Only this resource group, not your whole subscription.
  scope = azurerm_resource_group.main.id

  # Contributor = can create, change and delete resources,
  # but can't give permissions to others.
  role_definition_name = "Contributor"

  # principal = who receives the role.
  principal_id   = azurerm_user_assigned_identity.github.principal_id
  principal_type = "ServicePrincipal" # An app account, not a person.
}