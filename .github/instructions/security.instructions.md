applyTo: "**/*.cs"
---
# Reglas de seguridad permanentes (.NET)
- NUNCA SQL por concatenacion/interpolacion. SIEMPRE parametros.
- NUNCA secretos hardcodeados. Key Vault + Managed Identity o user-secrets.
- Passwords: SIEMPRE PBKDF2/bcrypt/Argon2, nunca MD5/SHA1.
- XML con DtdProcessing.Prohibit y XmlResolver=null.
- No registrar PII (DNI, telefono, email) ni secretos en logs.
- Toda accion sobre un recurso por id debe verificar autorizacion.