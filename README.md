#News API

Projekat koristi PostgreSQL bazu. Connection string se ne nalazi u appsettings.json već se čuva u user secrets.

Pre pokretanja aplikacije potrebno je podesiti connection string: 
"ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=newsdb;Username=postgres;Password=YourPasswordHere"