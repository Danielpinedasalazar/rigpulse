# ============================================================
# OUTPUTS: EXPOSE SELECTED RESULTS OF THE DEPLOYMENT
# ============================================================
#
# Each output has a local name and a value expression.
# Terraform evaluates the expression from the resource attributes it tracks.
# These outputs describe the deployed resources. They do not set app environment variables.

# ------------------------------------------------------------
# OUTPUT 1: PostgreSQL server hostname
# ------------------------------------------------------------

# FQDN means fully qualified domain name, the complete DNS name of the server.
# Example: rigpulse-db-abc123.postgres.database.azure.com
# The database name "rigpulse" is a separate part of the connection string.
output "db_host" {
  value = azurerm_postgresql_flexible_server.main.fqdn
}

# ------------------------------------------------------------
# OUTPUT 2: PostgreSQL administrator password
# ------------------------------------------------------------

# This reads the existing result generated in database.tf.
# The server administrator_password and local.db_connection use the same result.
output "db_password" {
  value     = random_password.db.result
  sensitive = true # Redact the value in normal plan and apply summaries.
}

# IMPORTANT: sensitive values can still be stored in state and saved plans.
# Requesting this output explicitly can reveal its contents. Keep those files private.

# ------------------------------------------------------------
# OUTPUT 3: Browser address of the React dashboard
# ------------------------------------------------------------

# web identifies the nginx app. ingress[0] selects its first ingress configuration.
# .fqdn returns just the hostname. Interpolation adds the HTTPS scheme for a browser.
# The API has its own hostname, which nginx receives through API_URL in apps.tf.
output "web_url" {
  value = "https://${azurerm_container_app.web.ingress[0].fqdn}"
}

# Which account GitHub will use. It's an id, not a password.
output "github_client_id" {
  value = azurerm_user_assigned_identity.github.client_id
}

# Which organization (your school's directory) the account belongs to.
output "tenant_id" {
  value = azurerm_user_assigned_identity.github.tenant_id
}

# The API's own address. We need it because nginx only forwards /api and /hubs.
output "api_url" {
  value = "https://${azurerm_container_app.api.ingress[0].fqdn}"
}