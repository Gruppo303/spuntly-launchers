using System;
using System.Collections.Generic;
using System.Globalization;

namespace Spuntly.Launchers;

/// <summary>
/// Words shown by the launcher plugins, in the six languages Spuntly's site
/// speaks first. Any other Windows language falls back to English.
/// Labels quoted from Spuntly (for example "Turn on access for other
/// programs") are copied word for word from Spuntly's own translations.
/// </summary>
public static class Texts
{
    /// <summary>Two-letter language in use; null = Windows display language.</summary>
    public static string? Language { get; set; }

    public static readonly string[] Languages = ["it", "en", "de", "es", "fr", "pt"];

    public static string Current
    {
        get
        {
            var lang = (Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName).ToLowerInvariant();
            return Array.IndexOf(Languages, lang) >= 0 ? lang : "en";
        }
    }

    public static string T(string key, params object[] args)
    {
        if (!Table.TryGetValue(key, out var row))
        {
            return key;
        }
        var i = Array.IndexOf(Languages, Current);
        var text = row[i < 0 ? 1 : i];
        return args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
    }

    // Order of every row: it, en, de, es, fr, pt.
    internal static readonly Dictionary<string, string[]> Table = new()
    {
        ["newNote"] = ["Nuova nota", "New note", "Neue Notiz", "Nueva nota", "Nouvelle note", "Nova nota"],
        ["newNoteEmptySub"] = [
            "Scrivi il testo e premi Invio. Invio adesso apre una nota vuota.",
            "Type the text and press Enter. Enter now opens an empty note.",
            "Text eingeben und Eingabe drücken. Eingabe jetzt öffnet eine leere Notiz.",
            "Escribe el texto y pulsa Intro. Intro ahora abre una nota vacía.",
            "Tapez le texte puis Entrée. Entrée maintenant ouvre une note vide.",
            "Digite o texto e pressione Enter. Enter agora abre uma nota vazia.",
        ],
        ["newNoteWith"] = [
            "Nuova nota: {0}", "New note: {0}", "Neue Notiz: {0}", "Nueva nota: {0}", "Nouvelle note : {0}", "Nova nota: {0}",
        ],
        ["newNoteWithSub"] = [
            "Invio la salva in Spuntly",
            "Enter saves it in Spuntly",
            "Eingabe speichert sie in Spuntly",
            "Intro la guarda en Spuntly",
            "Entrée l’enregistre dans Spuntly",
            "Enter salva a nota no Spuntly",
        ],
        ["saveInSpuntly"] = [
            "Salva in Spuntly: {0}", "Save in Spuntly: {0}", "In Spuntly speichern: {0}", "Guardar en Spuntly: {0}", "Enregistrer dans Spuntly : {0}", "Salvar no Spuntly: {0}",
        ],
        ["capture"] = [
            "Cattura rapida", "Quick capture", "Schnellerfassung", "Captura rápida", "Saisie rapide", "Captura rápida",
        ],
        ["captureSub"] = [
            "Apre la finestra della cattura rapida di Spuntly",
            "Opens Spuntly’s quick capture window",
            "Öffnet das Schnellerfassungsfenster von Spuntly",
            "Abre la ventana de captura rápida de Spuntly",
            "Ouvre la fenêtre de saisie rapide de Spuntly",
            "Abre a janela de captura rápida do Spuntly",
        ],
        ["toggleNotes"] = [
            "Mostra o nascondi i foglietti",
            "Show or hide sticky notes",
            "Haftnotizen ein- oder ausblenden",
            "Mostrar u ocultar las notas adhesivas",
            "Afficher ou masquer les notes adhésives",
            "Mostrar ou ocultar as notas adesivas",
        ],
        ["toggleNotesSub"] = [
            "Le note di Spuntly appoggiate sul desktop",
            "Spuntly’s notes on your desktop",
            "Die Notizen von Spuntly auf dem Desktop",
            "Las notas de Spuntly en el escritorio",
            "Les notes de Spuntly sur le bureau",
            "As notas do Spuntly na área de trabalho",
        ],
        ["openApp"] = ["Apri Spuntly", "Open Spuntly", "Spuntly öffnen", "Abrir Spuntly", "Ouvrir Spuntly", "Abrir o Spuntly"],
        ["openAppSub"] = [
            "Tutte le note, le liste e i promemoria",
            "All your notes, lists and reminders",
            "Alle Notizen, Listen und Erinnerungen",
            "Todas tus notas, listas y recordatorios",
            "Toutes vos notes, listes et rappels",
            "Todas as suas notas, listas e lembretes",
        ],
        ["searchNotes"] = [
            "Cerca nelle tue note", "Search your notes", "In deinen Notizen suchen", "Buscar en tus notas", "Rechercher dans vos notes", "Pesquisar nas suas notas",
        ],
        ["searchSetupSub"] = [
            "Per vederle qui: in Spuntly «Attiva l’accesso per altri programmi», poi incolla il «Token di accesso» nelle impostazioni di questo plugin. Invio apre la pagina giusta.",
            "To see them here: in Spuntly, «Turn on access for other programs», then paste the «Access token» into this plugin’s settings. Enter opens the right page.",
            "Um sie hier zu sehen: in Spuntly «Zugriff für andere Programme einschalten», dann das «Zugriffstoken» in die Einstellungen dieses Plugins einfügen. Eingabe öffnet die richtige Seite.",
            "Para verlas aquí: en Spuntly, «Activar el acceso para otros programas» y pega el «Token de acceso» en la configuración de este complemento. Intro abre la página correcta.",
            "Pour les voir ici : dans Spuntly, « Activer l’accès pour d’autres programmes », puis collez le « Jeton d’accès » dans les paramètres de ce module. Entrée ouvre la bonne page.",
            "Para vê-las aqui: no Spuntly, «Ativar o acesso para outros programas» e cole o «Token de acesso» nas configurações deste plugin. Enter abre a página certa.",
        ],
        ["searchOff"] = [
            "Spuntly è chiuso o l’accesso per altri programmi è spento",
            "Spuntly is closed or access for other programs is off",
            "Spuntly ist geschlossen oder der Zugriff für andere Programme ist aus",
            "Spuntly está cerrado o el acceso para otros programas está desactivado",
            "Spuntly est fermé ou l’accès pour d’autres programmes est désactivé",
            "O Spuntly está fechado ou o acesso para outros programas está desligado",
        ],
        ["searchOffSub"] = [
            "Invio apre Spuntly sulla pagina «Integrazioni»",
            "Enter opens Spuntly on the «Integrations» page",
            "Eingabe öffnet Spuntly auf der Seite «Integrationen»",
            "Intro abre Spuntly en la página «Integraciones»",
            "Entrée ouvre Spuntly sur la page « Intégrations »",
            "Enter abre o Spuntly na página «Integrações»",
        ],
        ["searchBadToken"] = [
            "Il token non vale più: copialo di nuovo da Spuntly",
            "The token is no longer valid: copy it again from Spuntly",
            "Das Token gilt nicht mehr: kopiere es erneut aus Spuntly",
            "El token ya no es válido: cópialo otra vez desde Spuntly",
            "Le jeton n’est plus valide : copiez-le à nouveau depuis Spuntly",
            "O token não vale mais: copie de novo no Spuntly",
        ],
        ["searchError"] = [
            "La ricerca in Spuntly non ha risposto",
            "Spuntly’s search didn’t answer",
            "Die Suche in Spuntly hat nicht geantwortet",
            "La búsqueda de Spuntly no respondió",
            "La recherche de Spuntly n’a pas répondu",
            "A pesquisa do Spuntly não respondeu",
        ],
        ["noResults"] = [
            "Nessuna nota contiene «{0}»",
            "No note contains «{0}»",
            "Keine Notiz enthält «{0}»",
            "Ninguna nota contiene «{0}»",
            "Aucune note ne contient « {0} »",
            "Nenhuma nota contém «{0}»",
        ],
        ["untitled"] = [
            "Nota senza titolo", "Untitled note", "Notiz ohne Titel", "Nota sin título", "Note sans titre", "Nota sem título",
        ],
        ["reminder"] = ["Promemoria {0}", "Reminder {0}", "Erinnerung {0}", "Recordatorio {0}", "Rappel {0}", "Lembrete {0}"],
        ["due"] = ["Scade {0}", "Due {0}", "Fällig {0}", "Vence {0}", "Échéance {0}", "Prazo {0}"],
        ["urgent"] = ["Urgente", "Urgent", "Dringend", "Urgente", "Urgent", "Urgente"],
        ["done"] = ["Fatta", "Done", "Erledigt", "Hecha", "Faite", "Feita"],
        ["archived"] = ["Archiviata", "Archived", "Archiviert", "Archivada", "Archivée", "Arquivada"],
        ["getSpuntly"] = [
            "Installa Spuntly (gratis)", "Get Spuntly (free)", "Spuntly holen (kostenlos)", "Instalar Spuntly (gratis)", "Installer Spuntly (gratuit)", "Instalar o Spuntly (grátis)",
        ],
        ["getSpuntlySub"] = [
            "Note rapide, foglietti sul desktop e promemoria per Windows. Questo plugin ha bisogno di Spuntly.",
            "Quick notes, desktop sticky notes and reminders for Windows. This plugin needs Spuntly.",
            "Schnelle Notizen, Haftnotizen auf dem Desktop und Erinnerungen für Windows. Dieses Plugin braucht Spuntly.",
            "Notas rápidas, notas adhesivas en el escritorio y recordatorios para Windows. Este complemento necesita Spuntly.",
            "Notes rapides, notes adhésives sur le bureau et rappels pour Windows. Ce module a besoin de Spuntly.",
            "Notas rápidas, notas adesivas na área de trabalho e lembretes para Windows. Este plugin precisa do Spuntly.",
        ],
        ["copyText"] = ["Copia il testo", "Copy the text", "Text kopieren", "Copiar el texto", "Copier le texte", "Copiar o texto"],
        ["openInMain"] = [
            "Apri nella finestra principale", "Open in the main window", "Im Hauptfenster öffnen", "Abrir en la ventana principal", "Ouvrir dans la fenêtre principale", "Abrir na janela principal",
        ],
        ["openNote"] = ["Apri la nota", "Open the note", "Notiz öffnen", "Abrir la nota", "Ouvrir la note", "Abrir a nota"],
        ["settingsPort"] = ["Porta", "Port", "Port", "Puerto", "Port", "Porta"],
        ["settingsToken"] = ["Token di accesso", "Access token", "Zugriffstoken", "Token de acceso", "Jeton d’accès", "Token de acesso"],
        ["settingsHelp"] = [
            "Facoltativo, serve solo per cercare nelle note. In Spuntly: Impostazioni › Integrazioni › «Attiva l’accesso per altri programmi», poi copia «Porta» e «Token di accesso» qui. Il plugin parla solo con Spuntly su questo PC (127.0.0.1).",
            "Optional, only needed to search your notes. In Spuntly: Settings › Integrations › «Turn on access for other programs», then copy «Port» and «Access token» here. The plugin only talks to Spuntly on this PC (127.0.0.1).",
            "Optional, nur für die Suche in den Notizen. In Spuntly: Einstellungen › Integrationen › «Zugriff für andere Programme einschalten», dann «Port» und «Zugriffstoken» hierher kopieren. Das Plugin spricht nur mit Spuntly auf diesem PC (127.0.0.1).",
            "Opcional, solo sirve para buscar en las notas. En Spuntly: Configuración › Integraciones › «Activar el acceso para otros programas» y copia aquí «Puerto» y «Token de acceso». El complemento solo habla con Spuntly en este PC (127.0.0.1).",
            "Facultatif, sert seulement à rechercher dans les notes. Dans Spuntly : Paramètres › Intégrations › « Activer l’accès pour d’autres programmes », puis copiez ici « Port » et « Jeton d’accès ». Le module ne parle qu’à Spuntly sur ce PC (127.0.0.1).",
            "Opcional, só serve para pesquisar nas notas. No Spuntly: Configurações › Integrações › «Ativar o acesso para outros programas» e copie aqui «Porta» e «Token de acesso». O plugin só fala com o Spuntly neste PC (127.0.0.1).",
        ],
        ["settingsTitle"] = ["Impostazioni", "Settings", "Einstellungen", "Configuración", "Paramètres", "Configurações"],
        ["settingsSaved"] = ["Salvato", "Saved", "Gespeichert", "Guardado", "Enregistré", "Salvo"],
        ["pluginDescription"] = [
            "Crea note e cerca nelle note di Spuntly",
            "Create notes and search your Spuntly notes",
            "Notizen anlegen und in Spuntly suchen",
            "Crea notas y busca en tus notas de Spuntly",
            "Créez des notes et cherchez dans vos notes Spuntly",
            "Crie notas e pesquise nas suas notas do Spuntly",
        ],
    };
}
