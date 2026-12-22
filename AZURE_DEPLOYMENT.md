# Deploying SkillSwap to Azure

You need an Azure account (Azure for Students works if you are eligible). Check the price of each
tier before creating it, and delete the resource group when you no longer need the site.

## Option A: Visual Studio (easiest)

1. Right-click the project > **Publish** > **Azure** > **Azure App Service (Windows)**.
2. Create a new App Service with the **.NET 10** runtime.
3. Create an **Azure SQL Database** (Azure portal > SQL databases > Create). In the SQL server's
   networking page, allow Azure services to access the server.
4. App Service > **Environment variables** > **Connection strings**: add
   - Name: `DefaultConnection`
   - Type: `SQLAzure`
   - Value: the ADO.NET connection string from the database, with your password filled in.
5. App Service > **Configuration**: turn **Web sockets** on and **HTTPS only** on.
6. Click **Publish**.

## Option B: Azure CLI

Replace every value in `<angle brackets>`. Server and app names must be globally unique.

```bash
az login
az group create -n skillswap-rg -l <region>

az sql server create -g skillswap-rg -n <sql-server-name> -u skilladmin -p "<strong-password>"
az sql server firewall-rule create -g skillswap-rg -s <sql-server-name> -n AllowAzure \
  --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
az sql db create -g skillswap-rg -s <sql-server-name> -n SkillSwapDB --service-objective Basic

az appservice plan create -g skillswap-rg -n skillswap-plan --sku B1
az webapp create -g skillswap-rg -p skillswap-plan -n <app-name> --runtime "dotnet:10"
az webapp config set -g skillswap-rg -n <app-name> --web-sockets-enabled true
az webapp update -g skillswap-rg -n <app-name> --https-only true

az webapp config connection-string set -g skillswap-rg -n <app-name> -t SQLAzure --settings \
  DefaultConnection="Server=tcp:<sql-server-name>.database.windows.net,1433;Database=SkillSwapDB;User ID=skilladmin;Password=<strong-password>;Encrypt=True;MultipleActiveResultSets=True"

dotnet publish "SkillSwap_Second delieverable.csproj" -c Release -o ../publish
cd ../publish && zip -r ../skillswap.zip . && cd ..
az webapp deploy -g skillswap-rg -n <app-name> --src-path skillswap.zip --type zip
```

If the runtime name is rejected, run `az webapp list-runtimes` and use the .NET 10 entry.

## Database

On first start the app applies the Identity migrations and runs `Database/SkillSwap_Schema.sql`,
so a new Azure database needs no manual setup. If the site loads but data pages fail, check
**Log stream** for "Database setup failed". Local data is not copied to Azure.

## Admin account and email (App Service > Environment variables)

| Name | Value |
|---|---|
| `AdminSeed__Email` | your admin email |
| `AdminSeed__Password` | a strong password (needs upper, lower, digit, symbol) |
| `AdminSeed__UserName` | optional, default `admin` |
| `Identity__RequireConfirmedEmail` | `true` to force email verification (needs the Smtp values) |
| `Smtp__Host`, `Smtp__Port`, `Smtp__User`, `Smtp__Password`, `Smtp__From` | your SMTP provider (confirmation and password-reset emails) |

The admin account is created on first start. Without the `AdminSeed` values there is no administrator.

## Connecting to the Azure database with SSMS or Azure Data Studio

1. Azure portal > your SQL server > **Networking** > add your own client IP as a firewall rule (or use *Add your client IPv4 address*).
2. In SSMS (Connect > Database Engine) or Azure Data Studio (New connection) enter
   Server `<sql-server-name>.database.windows.net`, Authentication *SQL Login*, the admin user and password,
   Database `SkillSwapDB`.
3. You can now browse the tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `Skills`, `ExchangeRequests`,
   `LearningSessions`, `Ratings`, ...) and run `Database/SkillSwap_Schema.sql` by hand if you prefer.
4. Remove the firewall rule for your IP when you are done.

## Check before sharing the link

- Open `https://<app-name>.azurewebsites.net`, register two students, send/accept a request, plan a session.
- Log in as the admin and open `/Admin`.
- Start a call between two accounts (needs HTTPS, which `azurewebsites.net` provides). Web sockets must be on (step 5).
- Keep one App Service instance (cache, session and SignalR are in memory).

## Notes

- Session and in-memory cache live inside one server. Keep **one instance**. Scaling out would
  need a distributed cache and a SignalR backplane (for example Azure SignalR Service).
- The Free tier limits WebSocket connections, so use Basic (B1) for a reliable demo.
- Never commit real passwords to `appsettings.json` or GitHub.

## After publishing, test

Register two accounts in two browsers, post a skill from each, send an exchange request and
confirm the other browser shows the notification without refreshing.

## Checking a deployed site

Open `https://<app-name>.azurewebsites.net/health`. It says **Healthy** when the app can reach the
database. If it says **Unhealthy**, check the `DefaultConnection` connection string (type `SQLAzure`),
the SQL server firewall option "Allow Azure services", and the database name, then restart the app.
Logged-in administrators can also open **Admin > Activity** to see the latest requests.
