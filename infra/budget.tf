# Sends you an email when this project has used 80% of $5 in a month.
# It only warns you. It does NOT stop anything.
resource "azurerm_consumption_budget_resource_group" "main" {
  name              = "${var.prefix}-budget"
  resource_group_id = azurerm_resource_group.main.id
  amount            = 5
  time_grain        = "Monthly" # Starts from zero every month.

  time_period {
    start_date = "2026-12-01T00:00:00Z" # Must be the first day of a month.
  }

  notification {
    operator       = "GreaterThanOrEqualTo"
    threshold      = 80 # Percent of the amount: 80% of $5 = $4.
    contact_emails = [var.alert_email]
  }
}