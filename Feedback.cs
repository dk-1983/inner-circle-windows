using System.Drawing;
using System.Windows.Forms;

internal enum Notice { Trust, InvalidServer, Connecting, Offline, Runtime, Blocked, Profile }
internal static class Feedback {
    internal static string CloseAlert(bool ru) { return ru ? "Закрыть уведомление" : "Dismiss notification"; }
    // Older servers only use fixed localized events.
    internal static string Alert(string message) {
        switch (message) {
        case "inner:test:ru": return "Уведомления Inner Circle включены.";
        case "inner:test:en": return "Inner Circle notifications are on.";
        case "inner:message:ru": return "Новое сообщение";
        case "inner:message:en": return "New message";
        case "inner:call:ru": return "Входящий звонок";
        case "inner:call:en": return "Incoming call";
        default: return null;
        }
    }
    // Warning in the tray, code desktop.preferences.
    internal static string PreferenceError(bool ru) {
        return ru ? "Не удалось изменить настройку. Проверьте права профиля Windows."
            : "Could not update the setting. Check your Windows profile permissions.";
    }
    internal static void Show(Label target, Notice code, bool ru) {
        string en, local;
        switch (code) {
        case Notice.Trust:
            en = "Enter a trusted Inner server. It provides the sign-in page and chat client.";
            local = "Укажите доверенный сервер Inner. Он загружает страницу входа и клиент чатов."; break;
        case Notice.InvalidServer:
            en = "Enter an HTTPS host, optionally with a port. Remove paths and links.";
            local = "Укажите HTTPS-домен и при необходимости порт. Уберите путь и параметры ссылки."; break;
        case Notice.Connecting:
            en = "Connecting…"; local = "Подключение…"; break;
        case Notice.Offline:
            en = "Could not load Inner. Check the address, certificate and network, then retry.";
            local = "Не удалось загрузить Inner. Проверьте адрес, сертификат и сеть. Повторите попытку."; break;
        case Notice.Runtime:
            en = "Check the WebView2 Runtime and write access to your local profile.";
            local = "Проверьте установку WebView2 Runtime и доступ на запись в локальный профиль."; break;
        case Notice.Profile:
            en = "Could not save this address. Check local profile permissions.";
            local = "Не удалось сохранить адрес. Проверьте права на запись в локальный профиль."; break;
        default:
            en = "Navigation outside this server is blocked. Check the server address.";
            local = "Переход за пределы сервера заблокирован. Проверьте адрес сервера."; break;
        }
        target.AccessibleName = code.ToString();
        target.ForeColor = code == Notice.Trust || code == Notice.Connecting
            ? Color.FromArgb(190,198,255) : code == Notice.Blocked || code == Notice.Profile
            ? Color.FromArgb(255,209,128) : Color.FromArgb(255,171,178);
        target.Text = ru ? local : en;
    }
}
