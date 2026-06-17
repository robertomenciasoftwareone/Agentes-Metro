name: owasp-mapping
description: Tabla OWASP Top 10 2021 para clasificar hallazgos.
---
# OWASP Top 10 2021
| Cat | Nombre | Senales en codigo |
|-----|--------|-------------------|
| A01 | Broken Access Control | IDOR, falta de [Authorize], acceso por id |
| A02 | Cryptographic Failures | MD5/SHA1 para passwords, TLS off, claves debiles |
| A03 | Injection | SQLi, OS command, concatenacion de entrada |
| A05 | Security Misconfiguration | XXE, headers ausentes, CORS abierto |
| A07 | Identification & Auth Failures | secretos hardcodeados, sesiones debiles |
| A09 | Logging & Monitoring Failures | log de datos sensibles, sin trazas |