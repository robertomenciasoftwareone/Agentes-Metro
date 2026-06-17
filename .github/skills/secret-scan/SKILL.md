name: secret-scan
description: Deteccion de secretos hardcodeados (API keys, contrasenas, connection strings).
---
# Secret Scanning (OWASP A07:2021)
## Patrones a detectar
- Connection strings con Password= / User ID= literales
- API keys: prefijos sk-, ghp_, AKIA, xoxb-
- const string o campos private con valor tipo credencial
## Soluciones canonicas
- Azure Key Vault + Managed Identity (cero secretos en codigo).
- Desarrollo: dotnet user-secrets / variables de entorno.
- Rotar de inmediato cualquier secreto commiteado (asumir comprometido).
## Severidad
Un secreto hardcodeado y commiteado es SIEMPRE Critico.