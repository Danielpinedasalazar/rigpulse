# ============================================================
# JOB 1: ANALYZE RECENT SENSOR MEASUREMENTS ON A SCHEDULE
# ============================================================
#
# An app in apps.tf accepts incoming requests. A job executes a task when triggered.
# One execution can launch container instances called replicas.
# The timeout and retry limit below apply to a replica within an execution.

resource "azurerm_container_app_job" "analyzer" {
  name                         = "${var.prefix}-analyzer" # Azure job name.
  resource_group_name          = azurerm_resource_group.main.name
  location                     = azurerm_resource_group.main.location
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption" # Profile defined in container-apps.tf.

  # ------------------------------------------------------------
  # STEP 1: Set the time limit and recurring trigger.
  # ------------------------------------------------------------

  replica_timeout_in_seconds = 300 # 300 / 60 = five minutes per replica.
  replica_retry_limit        = 0   # A failed replica receives no automatic retry.

  # Cron fields from left to right:
  #   minute   hour   day of month   month   day of week
  #    */10     *          *           *          *
  #
  # */10 means every tenth minute. Each remaining * accepts every allowed value.
  # Example UTC start times: 10:00, 10:10, 10:20 and 10:30.
  # These are scheduled clock times, independent of when the previous pass finished.
  schedule_trigger_config {
    cron_expression = "*/10 * * * *"
  }

  # ------------------------------------------------------------
  # STEP 2: Give the analyzer access to the same database as the API.
  # ------------------------------------------------------------

  # This job has its own secret. The API defines a separate secret with the same name.
  # Both values come from the shared local.db_connection expression in apps.tf.
  secret {
    name  = "db-connection"
    value = local.db_connection
  }

  # ------------------------------------------------------------
  # STEP 3: Run one analysis pass per scheduled execution.
  # ------------------------------------------------------------

  template {
    container {
      name   = "analyzer"
      image  = "${var.image_prefix}-analyzer:${var.image_tag}" # Image built by the analyzer Dockerfile.
      cpu    = 0.25                                            # Virtual CPUs for this replica.
      memory = "0.5Gi"                                         # 512 MiB.

      # The Dockerfile sets ENTRYPOINT to dotnet RigPulse.Analyzer.dll.
      # Adding this argument produces: dotnet RigPulse.Analyzer.dll --once
      # Program.cs sets Analyzer:Once to true. Worker.cs scans active runs immediately,
      # saves any new alerts and requests shutdown after the successful pass.
      args = ["--once"]

      # Analyzer -> PostgreSQL directly. No request to the API is required.
      env {
        name        = "ConnectionStrings__Db" # Read by GetConnectionString("Db").
        secret_name = "db-connection"         # Resolves the job's secret above.
      }

      # The job runs every 10 minutes, and 10 minutes = 600 readings per machine.
      # 900 covers them all, plus some extra in case a run starts late.
      # Your Mac keeps using 300, because there it runs every minute.
      env {
        name  = "Analyzer__WindowSize"
        value = "900"
      }
    }
  }

  # Wait for AzAPI to update the environment mode before creating this job.
  depends_on = [azapi_resource_action.standard_mode]

  # GitHub Actions changes the image on every deploy.
  # Terraform must not change it back.
  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }
}

# IMPORTANT: the schedule controls when the analyzer starts.
# WindowSize in RigPulse.Analyzer/appsettings.json controls how many rows it examines.
# At one sample per second, 600 rows can arrive per run between two scheduled starts.
# The current 300-row window can therefore leave older samples unexamined.

# ============================================================
# JOB 2: SIMULATE MACHINES WHEN SOMEONE STARTS AN EXECUTION
# ============================================================

resource "azurerm_container_app_job" "simulator" {
  name                         = "${var.prefix}-simulator"
  resource_group_name          = azurerm_resource_group.main.name
  location                     = azurerm_resource_group.main.location
  container_app_environment_id = azurerm_container_app_environment.main.id
  workload_profile_name        = "Consumption"

  # ------------------------------------------------------------
  # STEP 1: Define a manual job with a bounded runtime.
  # ------------------------------------------------------------

  # Worker.cs normally keeps producing samples until it receives a stop signal.
  # The timeout puts an upper bound on the replica's runtime.
  # Stopping the process does not send POST /api/runs/{id}/end to the API.
  replica_timeout_in_seconds = 1800 # 1,800 seconds = 30 minutes.
  replica_retry_limit        = 0    # Do not restart the replica on failure.

  # This empty block selects the manual trigger. Creating the job registers its
  # configuration. A separate start request launches an execution.
  manual_trigger_config {}

  # ------------------------------------------------------------
  # STEP 2: Send simulated measurements to the API over HTTPS.
  # ------------------------------------------------------------

  template {
    container {
      name   = "simulator"
      image  = "${var.image_prefix}-simulator:${var.image_tag}"
      cpu    = 0.25
      memory = "0.5Gi"

      # Read the API's public hostname, just as the web app does in apps.tf.
      # The reference also makes Terraform wait for the API resource.
      #
      # .NET maps Api__BaseUrl to Api:BaseUrl. Simulator/Program.cs reads that
      # setting into ApiOptions and assigns it to HttpClient.BaseAddress.
      # RigPulseApiClient then posts to /api/runs and /api/readings.
      env {
        name  = "Api__BaseUrl"
        value = "https://${azurerm_container_app.api.ingress[0].fqdn}"
      }
    }
  }
  # GitHub Actions changes the image on every deploy.
  # Terraform must not change it back.
  lifecycle {
    ignore_changes = [template[0].container[0].image]
  }
}
