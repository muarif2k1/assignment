
# Employee Management – ASP.NET Core MVC (.NET 8) + EF Core + SQL Server

A complete Employee Management application: registration with cascading Pincode → City → State → Country,
multiple past-experience records, secure photo upload, a searchable / filterable / server-paged listing,
and an extensible notification system (Email + In-App).

## Quick start (how to run the app)

**Prerequisites:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and SQL Server (LocalDB comes with Visual Studio; SQL Server Express/Developer or Docker also work).

```bash
git clone https://github.com/muarif2k1/assignment
cd EmployeeManagement
dotnet restore
dotnet run --project src/EmployeeManagement.Web
```

Then open **https://localhost:7180** (the exact URL is printed in the console).

* **Visual Studio:** open `EmployeeManagement.sln`, set `EmployeeManagement.Web` as the startup project and press **F5**.
* **Database:** nothing to do – the database, tables and sample master data are created automatically on first run.
  If your SQL Server is not LocalDB, change `ConnectionStrings:DefaultConnection` in `src/EmployeeManagement.Web/appsettings.json`.
* **Try it:** click *Add Employee*, enter pincode `400001` (3 localities), pick a city, upload a JPG/PNG (max 2 MB), add experience rows and save.
  Then check the *Notifications* page. Emails are written as `.eml` files to `src/EmployeeManagement.Web/App_Data/emails`.
* **Tests:** `dotnet test`

Full details (database options, SMTP, pincode lookup) are in section 1 below.

## Screenshots

| | |
|---|---|
| **Employee listing (empty state)** – search, department filter, page size 10/20/50, total count<br>![Empty listing](screenshots/01-employee-list-empty.png) | **Cascading location** – pincode 400001 returns 3 localities; State and Country fill automatically<br>![Cascading location](screenshots/02-cascading-location.png) |
| **Photo upload with preview and past experience** – add / remove experience rows<br>![Photo and experience](screenshots/03-photo-and-experience.png) | **Employee listing** – photo, name, email, department, city, state and View / Edit / Delete actions<br>![Employee list](screenshots/04-employee-list.png) |
| **Notifications** – Email and In-App channels with delivery status and attempts<br>![Notifications](screenshots/05-notifications.png) | **Employee details** – profile photo, location details and experience history<br>![Employee details](screenshots/06-employee-details.png) |

---------------------------------------------------------------------------------------------------

## 1. How to configure and run

### Prerequisites
* .NET 8 SDK
* SQL Server – any of: LocalDB (installed with Visual Studio), SQL Server Express/Developer, or Docker  
  `docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Your_password123" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest`

### Steps
1. Open `EmployeeManagement.sln` in Visual Studio 2022 (or use the CLI below).
2. Check the connection string in `src/EmployeeManagement.Web/appsettings.json`  
   (default = LocalDB: `Server=(localdb)\MSSQLLocalDB;Database=EmployeeManagementDb;Trusted_Connection=True;...`).  
   For Docker/SQL auth use e.g.  
   `Server=localhost,1433;Database=EmployeeManagementDb;User Id=sa;Password=Your_password123;TrustServerCertificate=True`
3. Run:
   ```bash
   dotnet restore
   dotnet run --project src/EmployeeManagement.Web
   ```
   or press **F5** in Visual Studio. Browse to the URL printed in the console (`https://localhost:7180`).

On first start the application creates the database, the tables **and the sample master data**
(departments, country, states, pincode locations) automatically.

### Database options (pick ONE)
| Option | How |
|---|---|
| **A. Automatic (default)** | Just run the app – schema + seed data are created from the EF model on start-up. |
| **B. SQL script** | Run `Database/EmployeeManagementDb.sql` in SSMS/Azure Data Studio (creates DB, tables, constraints, seed data). Then start the app – it detects the existing tables and leaves them alone. |
| **C. EF migrations** | `dotnet tool install --global dotnet-ef` then from the solution folder:<br>`dotnet ef migrations add InitialCreate --project src/EmployeeManagement.Web --output-dir Data/Migrations`<br>The app applies migrations automatically at start-up (or run `dotnet ef database update --project src/EmployeeManagement.Web`). Start from an empty/new database for this option. |

### Run the unit tests
```bash
dotnet test
```

### Email / notifications configuration
By default e-mails are written as `.eml` files to `src/EmployeeManagement.Web/App_Data/emails` (no SMTP server needed – open them with any mail client / text editor).
To send real mail set `Notifications:Email:UsePickupDirectory` to `false` and fill `Host`, `Port`, `UserName`, `Password`
(use user-secrets for the password: `dotnet user-secrets set "Notifications:Email:Password" "..."`).
To *see failure handling*, switch to SMTP mode with an empty/wrong host: the email notification shows as **Failed** on the Notifications page (with a Retry button) while the employee is still saved.

### Pincode lookup
Master tables (`Locations`, `States`, `Countries`) are seeded with sample pincodes, e.g.
`400001`, `400050` (Mumbai), `411001`, `411014` (Pune), `560001`, `560034` (Bengaluru), `110001`, `110016` (Delhi),
`600001`, `600020` (Chennai), `380001`, `500001`, `500081`, `700001` – most with several localities, so you can test the
"multiple cities for one pincode" case. Unknown pincodes are looked up through the public India Post API
(`https://api.postalpincode.in`) and cached into the master tables; set `Location:UseExternalLookup` to `false` to use only the seeded data.

---------------------------------------------------------------------------------------------------

## 2. Requirement → implementation map

| Task | Where |
|---|---|
| 1 Registration | `EmployeesController.Create/Edit`, `Views/Employees/_EmployeeForm.cshtml`, `ViewModels/EmployeeFormViewModel.cs` (DataAnnotations), unique e-mail check in `EmployeeService.ValidateAsync` **and** a unique DB index, departments from the `Departments` table |
| 2 Cascading location | `LocationController.Lookup` → `LocationService` (master tables, external fallback + cache), `wwwroot/js/employee-form.js` (clears on pincode change, multi-city select, invalid / not-found / service-down messages) |
| 3 Experience | `Employee 1—* EmployeeExperience` (cascade delete), dynamic rows (add/remove) in the form, add/edit/remove diffing in `EmployeeService.SyncExperiences`, date rules in `ExperienceViewModel.Validate` + DB CHECK constraint |
| 4 Photo | `Services/Photos/*` – whitelist, 2 MB cap, magic-byte check, random names, stored outside `wwwroot`, streamed via `EmployeesController.Photo`, preview + replace + remove |
| 5 Listing | `EmployeeService.GetPagedAsync` (Skip/Take in SQL), partial name search, department filter, page sizes 10/20/50, total count, filters kept in the GET query string and in the delete redirect |
| 6 Notifications | `Notifications/*` – see section 3 |
| 7 Quality | Controllers → Services → EF Core, async everywhere, anti-forgery on all POSTs, global exception handler + friendly status pages, logging |

---------------------------------------------------------------------------------------------------

## 3. Notification design pattern (short explanation)

**Pattern: Observer (publish/subscribe) with the Strategy pattern for the channels.**

* `EmployeeService` raises an `EmployeeEvent` (Created / Updated / Deleted) **after** the database commit and hands it to `INotificationService`.
* `NotificationService` (the publisher) knows only the abstraction `INotificationChannel`. All channels are injected as `IEnumerable<INotificationChannel>` (Dependency Injection) and every one of them receives each event – these are the "observers".
* Each channel is a *strategy* for **how** a message is delivered: `EmailNotificationChannel` (MailKit / SMTP or .eml pickup) and `InAppNotificationChannel`.
* For every event × channel a `Notification` row is written (`Pending` → `Sent` / `Failed`, attempt count, error text). Delivery is retried (`Notifications:MaxAttempts`) and failed ones can be retried manually from the Notifications page.
* **Failure isolation:** notifications are published only after `SaveChanges` has succeeded, inside their own `try/catch` and with their own `DbContext`; a failing channel never blocks other channels and never rolls back or fails the employee operation.

**Why this pattern?** Employee code must not know *who* is interested or *how* they are told (low coupling). Observer gives "one event → many receivers"; Strategy gives interchangeable delivery
mechanisms; together they satisfy the Open/Closed principle: new channels are added without modifying existing code.

**Adding a new channel (e.g. SMS)** – 2 steps, no change to employee code or the dispatcher:
1. Create `SmsNotificationChannel : INotificationChannel` (`Name`, `ResolveRecipient`, `SendAsync`).
2. Register it in `NotificationServiceCollectionExtensions`: `services.AddNotificationChannel<SmsNotificationChannel>();`  
   (The channel name is stored as text, so no enum / migration change is needed; the Notifications page picks it up automatically.)


---------------------------------------------------------------------------------------------------

## 4. Project layout

```
EmployeeManagement.sln
Database/EmployeeManagementDb.sql        schema + sample master data
src/EmployeeManagement.Web
  Controllers/        Employees, Location (JSON lookup), Notifications, Home
  Domain/Entities/    Department, Country, State, Location, Employee, EmployeeExperience, Notification
  Data/               AppDbContext, SeedData, DatabaseInitializer
  Services/           Employees/, Locations/, Photos/, Common/
  Notifications/      INotificationChannel, Email + InApp channels, NotificationService, query service, templates
  ViewModels/  ViewComponents/  Views/  wwwroot/
tests/EmployeeManagement.Tests            xUnit tests (service logic, validation, notification failure handling)
```

---------------------------------------------------------------------------------------------------

## 6. Known limitations / notes (honest list)

* No authentication / authorisation – the task did not ask for it. Everything is open; adding `[Authorize]` and Identity would be the next step.
* Notifications are delivered synchronously (after the commit, isolated, with retries). For production use a background queue (`Channel<T>` + `BackgroundService`, Hangfire, or an outbox) so slow SMTP never delays the HTTP response.
* "City" is the post-office/locality name from the master data / India Post API. The seeded pincodes are sample data, not a complete national directory (the external lookup fills the gaps).
* Pincode validation is Indian-format (6 digits, first digit 1-9).
* Concurrent edits use last-write-wins (no `rowversion`).
* The UI loads Bootstrap, jQuery and Bootstrap Icons from a CDN – an internet connection is needed for styling (not for the application logic).
* EF migrations are not pre-generated; use option A, B or C above.
* The application has been built and run locally (see screenshots). Run `dotnet test` to execute the unit tests in your environment.
