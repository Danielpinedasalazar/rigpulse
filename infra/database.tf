# ============================================================
# POSTGRESQL: CREATE A SERVER, AN APPLICATION DATABASE AND ACCESS RULES
# ============================================================
#
# The server has a network address, administrator account and storage.
# The database is a named collection of tables inside that server.
# RigPulseDbContext and the EF Core migrations describe those tables.

# ------------------------------------------------------------
# STEP 1: Generate a suffix for the server's DNS name.
# ------------------------------------------------------------

# "db_suffix" is Terraform's local label for this random_string resource.
# A generated suffix reduces the chance of a name collision with another server.
# Example: var.prefix = "rigpulse" and result = "abc123" give "rigpulse-db-abc123".
resource "random_string" "db_suffix" {
  length  = 6     # Generate six characters.
  upper   = false # Exclude uppercase letters.
  special = false # Exclude punctuation and other special characters.
}

# ------------------------------------------------------------
# STEP 2: Generate one password and reuse it wherever required.
# ------------------------------------------------------------

# The Random provider saves the generated result in Terraform state.
# An ordinary apply can reuse it. Replacing this resource generates a new password.
# Both the server below and local.db_connection in apps.tf read random_password.db.result.
resource "random_password" "db" {
  length      = 24    # Total number of characters.
  special     = false # Excludes separators such as the semicolon used in connection strings.
  min_upper   = 1     # At least one uppercase letter.
  min_lower   = 1     # At least one lowercase letter.
  min_numeric = 1     # At least one digit.
}

# ------------------------------------------------------------
# STEP 3: Provision the Azure PostgreSQL Flexible Server.
# ------------------------------------------------------------

resource "azurerm_postgresql_flexible_server" "main" {
  # The two interpolations combine an input variable and a generated resource attribute.
  # Terraform can calculate this name once random_string.db_suffix.result is available.
  name                = "${var.prefix}-db-${random_string.db_suffix.result}"
  resource_group_name = azurerm_resource_group.main.name     # Group declared in main.tf.
  location            = azurerm_resource_group.main.location # Copy its Azure region.

  # The SKU is the Azure compute size. Storage is configured separately.
  # These settings describe capacity. Billing and any credits depend on the subscription.
  version    = "17"              # Same PostgreSQL major version as the local Compose service.
  sku_name   = "B_Standard_B1ms" # Burstable compute tier and selected instance size.
  storage_mb = 32768             # 32 x 1024 MB of configured storage.

  # PostgreSQL authenticates clients with these credentials.
  # The username also appears in the connection string assembled in apps.tf.
  administrator_login    = "rigpulse_admin"
  administrator_password = random_password.db.result

  # Enable the server's public network endpoint. The firewall rules below determine which
  # sources can reach it. PostgreSQL still checks the connecting client's credentials.
  public_network_access_enabled = true

  # Azure can assign an availability zone within the selected region.
  # During later updates, ignore_changes tells Terraform to leave this property alone
  # if the observed zone differs. It still manages the other server settings.
  lifecycle {
    ignore_changes = [zone]
  }
}

# ------------------------------------------------------------
# STEP 4: Create the named database inside that server.
# ------------------------------------------------------------

# server_id expects the Azure resource ID, a path identifying the parent server.
# The client connection string instead uses the server's .fqdn as its network host.
resource "azurerm_postgresql_flexible_server_database" "main" {
  name      = "rigpulse" # Matches Database=rigpulse in local.db_connection.
  server_id = azurerm_postgresql_flexible_server.main.id
}

# IMPORTANT: creating the database does not run the C# migrations.
# The API checks Database:MigrateOnStartup in Program.cs. Compose sets that flag locally.
# The Azure API definition in apps.tf does not set it.

# ------------------------------------------------------------
# STEP 5: Define which network sources may reach the server.
# ------------------------------------------------------------

# Azure PostgreSQL gives the 0.0.0.0 to 0.0.0.0 range a special meaning.
# It permits Azure service connections, including sources outside this subscription.
# This rule is broader than allowing only the RigPulse API and analyzer.
resource "azurerm_postgresql_flexible_server_firewall_rule" "azure" {
  name             = "allow-azure-services"
  server_id        = azurerm_postgresql_flexible_server.main.id # Apply to this server.
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}

# For an ordinary public IPv4 address, equal endpoints select one address.
# The rule identifies the network's public IP. Other devices sharing that public
# address can also reach the server and would still need database credentials.
resource "azurerm_postgresql_flexible_server_firewall_rule" "my_mac" {
  name             = "allow-my-mac"
  server_id        = azurerm_postgresql_flexible_server.main.id
  start_ip_address = var.my_ip # First allowed address, supplied by local.auto.tfvars.
  end_ip_address   = var.my_ip # Same last address gives a one-address range.
}
