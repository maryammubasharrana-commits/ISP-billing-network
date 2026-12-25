# NetFlow ISP Billing

ASP.NET Core MVC project: public website, customer and admin sign up with email OTP, and the admin dashboard.

## Run
```
dotnet user-secrets set "Email:User" "yourgmail@gmail.com"
dotnet user-secrets set "Email:AppPassword" "your16letterapppassword"
dotnet run
```
Open http://localhost:5080

## Admin sign up
The admin sign-up form asks for an access code. Change it in `appsettings.json` (`Admin:AccessCode`).

## Folders
- `Controllers` - Home (public pages), Account (sign up / sign in / OTP), Admin (dashboard pages)
- `Views/Home`, `Views/Account`, `Views/Admin` - the pages; `Views/Shared` - the three layouts
- `Services`, `Models` - email, OTP and account code
- `wwwroot/css`, `wwwroot/js` - styles and scripts of each page

## Database
1. Open `database.sql` in SSMS, connect to `(localdb)\MSSQLLocalDB`, press Execute (once).
2. `dotnet restore` then `dotnet run`.
3. Admin > Packages: add stock first (all packages start at 0).
4. `Billing:AutoApprove` in appsettings.json: true = automatic activation, false = admin approves.
