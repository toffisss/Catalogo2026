using System.IO;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Catalogo2026
{
    /// <summary>
    /// Crea y configura el navegador Edge incrustado (WebView2) que usan las
    /// interfaces naturales web: gestos (MediaPipe) y realidad aumentada (AR.js).
    /// </summary>
    public static class NavegadorIntegrado
    {
        /// <summary>Dominio virtual que apunta a la carpeta del .exe (Gestos, RA, Imagenes).</summary>
        public const string Host = "catalogo.local";

        /// <summary>
        /// Crea un WebView2 dentro de <paramref name="contenedor"/>, le da permiso de cámara y
        /// mapea https://catalogo.local/ a la carpeta del programa (https = contexto
        /// seguro, necesario para usar la webcam). Después navega a <paramref name="pagina"/>.
        /// Los mensajes de la página (postMessage) llegan a <paramref name="alRecibirMensaje"/>.
        /// </summary>
        public static async Task<WebView2> CrearAsync(Border contenedor, string pagina,
            EventHandler<CoreWebView2WebMessageReceivedEventArgs> alRecibirMensaje)
        {
            var web = new WebView2();
            contenedor.Child = web;

            // Los datos del navegador (caché, permisos) van a AppData, no junto al .exe
            string datos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                        "Catalogo2026", "WebView2");
            var entorno = await CoreWebView2Environment.CreateAsync(null, datos);
            await web.EnsureCoreWebView2Async(entorno);

            var core = web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            // La cámara se concede sin preguntar: las páginas son nuestras
            core.PermissionRequested += (s, e) =>
            {
                if (e.PermissionKind == CoreWebView2PermissionKind.Camera)
                    e.State = CoreWebView2PermissionState.Allow;
            };
            core.WebMessageReceived += alRecibirMensaje;   // antes de navegar: no se pierde ningún mensaje
            core.SetVirtualHostNameToFolderMapping(Host, AppContext.BaseDirectory,
                                                   CoreWebView2HostResourceAccessKind.Allow);
            core.Navigate($"https://{Host}/{pagina}");
            return web;
        }
    }
}
