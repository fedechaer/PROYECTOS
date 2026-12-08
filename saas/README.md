# SaaS B2B

Productos con suscripción mensual para empresas (separado de las webs de barrio de la raíz del repo).

```
saas/
├── viabilidad.md     ← análisis: ideas evaluadas, números, stack, plan de 90 días
└── entregas/         ⭐ Demo: remito digital con firma, foto y ubicación (distribuidoras y fleteros)
    └── index.html       un solo archivo, sin dependencias, datos guardados en el navegador
```

## Demo "Entregas"

Para mostrar en entrevistas de validación. Tiene dos vistas:

- **Panel** (dueño/despachante): reparto del día, avance por chofer, rechazos y comprobantes.
- **App del chofer** (celular): lista de paradas → resultado → nombre, firma, foto → comprobante para mandar por WhatsApp.

Con GitHub Pages queda en `https://fedechaer.github.io/proyectos/saas/entregas/`.

Es solo una maqueta: no tiene backend ni login. El MVP real se describe en [`viabilidad.md`](viabilidad.md#stack-recomendado-aprovechando-c).
