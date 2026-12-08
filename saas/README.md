# SaaS B2B

Productos con suscripción mensual para empresas (separado de las webs de barrio de la raíz del repo).

```
saas/
├── viabilidad.md     ← análisis: ideas evaluadas, números, stack, plan de 90 días
├── entregas-app/     ⭐ El sistema real: C# / ASP.NET Core + SQLite local, multi-empresa, con tests
└── entregas/         Maqueta liviana (un HTML) para mostrar rápido en el celular sin levantar nada
```

## Demo "Entregas"

Para mostrar en entrevistas de validación. Tiene dos vistas:

- **Panel** (dueño/despachante): reparto del día, avance por chofer, rechazos y comprobantes.
- **App del chofer** (celular): lista de paradas → resultado → nombre, firma, foto → comprobante para mandar por WhatsApp.

Es solo una maqueta: no tiene backend ni login. El sistema que funciona de verdad está en
[`entregas-app/`](entregas-app/): ahí está cómo levantarlo.
