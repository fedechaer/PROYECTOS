using AvisoRespuestas;

namespace AvisoRespuestas.Tests;

public class ReglaRespuestaTests
{
    private static MailEntrante Mail(string de = "Juan Rodriguez <juan@ejemplo.uy>", string resumen = "Hola Federico") =>
        new("m2", "t1", de, "Re: Consulta", resumen);

    private static MensajeHilo Msj(string id, params string[] etiquetas) => new(id, etiquetas);

    [Fact]
    public void Avisa_si_yo_mande_un_mail_antes_en_la_conversacion()
    {
        var aviso = ReglaRespuesta.Evaluar(Mail(), [Msj("m1", "SENT"), Msj("m2", "INBOX", "UNREAD")]);

        Assert.NotNull(aviso);
        Assert.False(aviso.EsRebote);
        Assert.StartsWith("📩 Te respondió Juan Rodriguez <juan@ejemplo.uy>", aviso.Texto);
        Assert.Contains("Asunto: Re: Consulta", aviso.Texto);
        Assert.EndsWith("https://mail.google.com/mail/u/0/#all/t1", aviso.Texto);
    }

    [Fact]
    public void No_avisa_newsletters_ni_alertas()
    {
        var aviso = ReglaRespuesta.Evaluar(Mail("LinkedIn <jobs@linkedin.com>"), [Msj("m2", "INBOX", "CATEGORY_UPDATES")]);
        Assert.Null(aviso);
    }

    [Fact]
    public void El_propio_mail_no_cuenta_como_enviado_por_mi()
    {
        // Caso raro: el mail entrante tiene SENT (por ejemplo, me escribo a mí mismo). No debería avisar por sí solo.
        var aviso = ReglaRespuesta.Evaluar(Mail(), [Msj("m2", "SENT", "INBOX")]);
        Assert.Null(aviso);
    }

    [Fact]
    public void Detecta_rebotes()
    {
        var aviso = ReglaRespuesta.Evaluar(Mail("Mail Delivery Subsystem <mailer-daemon@googlemail.com>"), [Msj("m1", "SENT"), Msj("m2", "INBOX")]);
        Assert.NotNull(aviso);
        Assert.True(aviso.EsRebote);
        Assert.StartsWith("⚠️ Rebotó un mail tuyo", aviso.Texto);
    }

    [Fact]
    public void Limpia_el_resumen_de_html_y_espacios_y_lo_recorta()
    {
        var largo = "Couldn&#39;t   be\n delivered " + new string('x', 300);
        var aviso = ReglaRespuesta.Evaluar(Mail(resumen: largo), [Msj("m1", "SENT"), Msj("m2", "INBOX")])!;
        Assert.StartsWith("Couldn't be delivered", aviso.Resumen);
        Assert.Equal(ReglaRespuesta.LargoResumen + 1, aviso.Resumen.Length); // + "…"
    }

    [Fact]
    public void Remitente_y_asunto_vacios_tienen_texto_por_defecto()
    {
        var aviso = ReglaRespuesta.Evaluar(new MailEntrante("m2", "t1", "", " ", ""), [Msj("m1", "SENT")])!;
        Assert.Equal("(remitente desconocido)", aviso.De);
        Assert.Equal("(sin asunto)", aviso.Asunto);
        Assert.DoesNotContain("\"", aviso.Texto);
    }
}
