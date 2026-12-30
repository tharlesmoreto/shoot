using System.Collections.Generic;

internal static class AppLanguage
{
    public static int Selected;
    private static readonly Dictionary<string, string[]> Translations = new Dictionary<string, string[]>
    {
        { "Geral", new[] { "General", "General" } },
        { "Teclas de atalho", new[] { "Shortcuts", "Atajos" } },
        { "Formatos", new[] { "Formats", "Formatos" } },
        { "Idioma", new[] { "Language", "Idioma" } },
        { "Reutilizar a última área selecionada", new[] { "Reuse the last selected area", "Reutilizar la última área seleccionada" } },
        { "Usar o Shoot como principal no Print Screen", new[] { "Use Shoot for Print Screen", "Usar Shoot para Impr Pant" } },
        { "Iniciar com o Windows", new[] { "Start with Windows", "Iniciar con Windows" } },
        { "Formato padrão ao salvar", new[] { "Default file format", "Formato de archivo predeterminado" } },
        { "Qualidade do print", new[] { "Screenshot quality", "Calidad de la captura" } },
        { "Captura", new[] { "Capture", "Captura" } },
        { "Abrir seleção", new[] { "Open capture selection", "Abrir la selección de captura" } },
        { "Copiar print", new[] { "Copy screenshot", "Copiar captura" } },
        { "Baixar print", new[] { "Download screenshot", "Descargar captura" } },
        { "Fixar print", new[] { "Pin screenshot", "Fijar captura" } },
        { "Edição", new[] { "Editing", "Edición" } },
        { "Desfazer", new[] { "Undo", "Deshacer" } },
        { "Refazer", new[] { "Redo", "Rehacer" } },
        { "Grifar em linha reta", new[] { "Highlight in a straight line", "Resaltar en línea recta" } },
        { "Mover recorte sem marcações", new[] { "Move unmarked selection", "Mover selección sin marcas" } },
        { "Apagar marcação ou texto", new[] { "Erase a mark or text", "Borrar una marca o texto" } },
        { "Reabrir a espessura", new[] { "Reopen thickness menu", "Volver a abrir el grosor" } },
        { "Editar anotação", new[] { "Edit text note", "Editar anotación" } },
        { "Confirmar texto", new[] { "Confirm text", "Confirmar texto" } },
        { "Cancelar edição ou seleção", new[] { "Cancel editing or selection", "Cancelar edición o selección" } },
        { "Print fixado e bandeja", new[] { "Pinned screenshot and system tray", "Captura fijada y bandeja" } },
        { "Ajustar zoom do print fixado", new[] { "Zoom pinned screenshot", "Ajustar el zoom de la captura" } },
        { "Desafixar print", new[] { "Unpin screenshot", "Desfijar captura" } },
        { "Capturar pela bandeja", new[] { "Capture from the system tray", "Capturar desde la bandeja" } },
        { "Abrir menu do Shoot", new[] { "Open the Shoot menu", "Abrir el menú de Shoot" } },
        { "Shift + arrastar", new[] { "Shift + drag", "Mayús + arrastrar" } },
        { "Alt + arrastar", new[] { "Alt + drag", "Alt + arrastrar" } },
        { "Arraste com a borracha", new[] { "Drag with the eraser", "Arrastrar con el borrador" } },
        { "Clique na ferramenta ativa", new[] { "Click the active tool", "Clic en la herramienta activa" } },
        { "Duplo clique no texto", new[] { "Double-click the text", "Doble clic en el texto" } },
        { "Scroll do mouse", new[] { "Mouse wheel", "Rueda del ratón" } },
        { "Duplo clique ou Esc", new[] { "Double-click or Esc", "Doble clic o Esc" } },
        { "Clique esquerdo no ícone", new[] { "Left-click the icon", "Clic izquierdo en el icono" } },
        { "Clique direito no ícone", new[] { "Right-click the icon", "Clic derecho en el icono" } },
        { "Selecionar área", new[] { "Select area", "Seleccionar área" } },
        { "Tela inteira", new[] { "Full screen", "Pantalla completa" } },
        { "Configurações", new[] { "Settings", "Configuración" } },
        { "Sair do Shoot", new[] { "Exit Shoot", "Salir de Shoot" } },
        { "Minimizar", new[] { "Minimize", "Minimizar" } },
        { "Maximizar", new[] { "Maximize", "Maximizar" } },
        { "Fechar", new[] { "Close", "Cerrar" } },
        { "Não foi possível alterar a inicialização com o Windows.", new[] { "Could not change the Windows startup setting.", "No se pudo cambiar el inicio con Windows." } },
        { "Falha na captura. ", new[] { "Capture failed. ", "Error de captura. " } },
        { "Print fixado", new[] { "Pinned screenshot", "Captura fijada" } },
        { "Desafixar", new[] { "Unpin", "Desfijar" } },
        { "Não foi possível exibir o print fixado.", new[] { "Could not display the pinned screenshot.", "No se pudo mostrar la captura fijada." } },
        { "Imagem PNG (*.png)|*.png|Imagem JPEG (*.jpg)|*.jpg", new[] { "PNG image (*.png)|*.png|JPEG image (*.jpg)|*.jpg", "Imagen PNG (*.png)|*.png|Imagen JPEG (*.jpg)|*.jpg" } },
        { "Mover", new[] { "Move", "Mover" } },
        { "Lápis", new[] { "Pencil", "Lápiz" } },
        { "Retângulo de contorno", new[] { "Rectangle outline", "Contorno rectangular" } },
        { "Retângulo preenchido", new[] { "Filled rectangle", "Rectángulo relleno" } },
        { "Linha reta", new[] { "Straight line", "Línea recta" } },
        { "Seta", new[] { "Arrow", "Flecha" } },
        { "Marca-texto", new[] { "Highlighter", "Resaltador" } },
        { "Adicionar texto", new[] { "Add text", "Añadir texto" } },
        { "Borracha", new[] { "Eraser", "Borrador" } },
        { "Escolher cor", new[] { "Choose color", "Elegir color" } },
        { "Espessura", new[] { "Stroke width", "Grosor" } },
        { "Opacidade", new[] { "Opacity", "Opacidad" } },
        { "Opacidade do marca-texto", new[] { "Highlighter opacity", "Opacidad del resaltador" } },
        { "Desfazer (Ctrl+Z)", new[] { "Undo (Ctrl+Z)", "Deshacer (Ctrl+Z)" } },
        { "Refazer (Ctrl+Y)", new[] { "Redo (Ctrl+Y)", "Rehacer (Ctrl+Y)" } },
        { "Copiar (Ctrl+C)", new[] { "Copy (Ctrl+C)", "Copiar (Ctrl+C)" } },
        { "Baixar (Ctrl+S)", new[] { "Download (Ctrl+S)", "Descargar (Ctrl+S)" } },
        { "Fixar na tela (Ctrl+F)", new[] { "Pin to screen (Ctrl+F)", "Fijar en pantalla (Ctrl+F)" } },
        { "Cancelar (Esc)", new[] { "Cancel (Esc)", "Cancelar (Esc)" } },
        { "A área de transferência está ocupada. Tente copiar novamente.", new[] { "The clipboard is busy. Try copying again.", "El portapapeles está ocupado. Intenta copiar de nuevo." } },
        { "Falha ao salvar", new[] { "Could not save", "No se pudo guardar" } },
        { "Arraste para selecionar · Esc para cancelar", new[] { "Drag to select · Esc to cancel", "Arrastra para seleccionar · Esc para cancelar" } },
        { "Texto da marcação", new[] { "Annotation text", "Texto de la anotación" } }
    };

    public static string Get(string text)
    {
        string[] choices;
        return Selected > 0 && Selected <= 2 && Translations.TryGetValue(text, out choices)
            ? choices[Selected - 1] : text;
    }

    public static bool HasTranslation(string text) { return Translations.ContainsKey(text); }
}
