name: sql-injection
description: Deteccion y remediacion de inyeccion SQL en .NET.
---
# SQL Injection (OWASP A03:2021)
## Patrones a detectar
- Concatenacion: "SELECT ... WHERE x = '" + input + "'"
- Interpolacion: $"... WHERE id = {input}"
- Entrada de usuario que llega a SqlCommand sin parametrizar
## Remediacion canonica
const string sql = "SELECT * FROM Properties WHERE City = @city";
using var cmd = new SqlCommand(sql, conn);
cmd.Parameters.Add("@city", SqlDbType.NVarChar, 100).Value = city;
## Extra
- Validacion allow-list en el borde. Minimo privilegio en la cuenta SQL. EF Core + LINQ.