using System.Collections.Generic;

internal sealed class InstallerLanguage
{
    public static readonly InstallerLanguage[] Supported =
    {
        new InstallerLanguage("pt-BR", "Português do Brasil", 0),
        new InstallerLanguage("en", "English", 1),
        new InstallerLanguage("es", "Español", 2)
    };

    private static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>
    {
        { "title", new[] { "Instalador do Shoot", "Shoot Installer", "Instalador de Shoot" } },
        { "language", new[] { "Idioma", "Language", "Idioma" } },
        { "license", new[] { "Licença", "License", "Licencia" } },
        { "install", new[] { "Instalação", "Installation", "Instalación" } },
        { "chooseLanguage", new[] { "Selecionar idioma do instalador", "Select Setup Language", "Seleccionar idioma del instalador" } },
        { "languageHint", new[] { "Selecione o idioma da instalação.", "Select the installation language.", "Selecciona el idioma de instalación." } },
        { "agreement", new[] { "Contrato de Licença de Uso (EULA)", "End-User License Agreement (EULA)", "Contrato de licencia de usuario final (EULA)" } },
        { "accept", new[] { "Li e concordo com o Contrato de Licença e os Termos de Uso da empresa Shoot.",
            "I have read and agree to Shoot's End-User License Agreement and Terms of Use.",
            "He leído y acepto el Contrato de licencia y las condiciones de uso de la empresa Shoot." } },
        { "licenseHint", new[] { "Leia o contrato antes de continuar.", "Read the agreement before continuing.", "Lee el contrato antes de continuar." } },
        { "installHint", new[] { "Escolha onde o Shoot será instalado.", "Choose where to install Shoot.", "Elige dónde instalar Shoot." } },
        { "installing", new[] { "Instalando o Shoot", "Installing Shoot", "Instalando Shoot" } },
        { "installingHint", new[] { "Aguarde enquanto o instalador copia os arquivos.", "Wait while Setup copies the files.", "Espera mientras el instalador copia los archivos." } },
        { "finishHint", new[] { "O Shoot está pronto para usar.", "Shoot is ready to use.", "Shoot está listo para usar." } },
        { "ok", new[] { "OK", "OK", "Aceptar" } },
        { "continue", new[] { "Continuar", "Continue", "Continuar" } },
        { "back", new[] { "Voltar", "Back", "Atrás" } },
        { "cancel", new[] { "Cancelar", "Cancel", "Cancelar" } },
        { "destination", new[] { "Pasta de instalação", "Installation folder", "Carpeta de instalación" } },
        { "browse", new[] { "Procurar…", "Browse…", "Examinar…" } },
        { "installAction", new[] { "Instalar", "Install", "Instalar" } },
        { "closeBeforeInstall", new[] { "Feche o Shoot pela opção Sair no menu da bandeja e tente instalar novamente.", "Quit Shoot from its system tray menu, then try installing again.", "Cierra Shoot desde la opción Salir del menú de la bandeja y vuelve a intentar la instalación." } },
        { "closeBeforeUninstall", new[] { "O Shoot ainda está aberto. Feche-o para prosseguir.", "Shoot is still open. Close it to continue.", "Shoot sigue abierto. Ciérralo para continuar." } },
        { "uninstallTitle", new[] { "Desinstalador do Shoot", "Shoot Uninstaller", "Desinstalador de Shoot" } },
        { "uninstallAction", new[] { "Desinstalar", "Uninstall", "Desinstalar" } },
        { "uninstallNotice", new[] { "Você vai desinstalar o Shoot", "You are about to uninstall Shoot", "Vas a desinstalar Shoot" } },
        { "uninstallFiles", new[] { "Removendo arquivos do Shoot…", "Removing Shoot files…", "Eliminando los archivos de Shoot…" } },
        { "uninstallShortcut", new[] { "Removendo atalhos e a inicialização automática…", "Removing shortcuts and startup registration…", "Eliminando accesos directos y el inicio automático…" } },
        { "uninstallRegistry", new[] { "Removendo o registro no Windows…", "Removing the Windows registration…", "Eliminando el registro en Windows…" } },
        { "uninstallDone", new[] { "Desinstalação concluída.", "Uninstallation complete.", "Desinstalación completada." } },
        { "uninstallError", new[] { "Não foi possível remover o Shoot. Tente novamente.", "Shoot could not be removed. Try again.", "No se pudo eliminar Shoot. Inténtalo de nuevo." } },
        { "preparing", new[] { "Preparando os arquivos…", "Preparing files…", "Preparando los archivos…" } },
        { "copying", new[] { "Copiando o Shoot…", "Copying Shoot…", "Copiando Shoot…" } },
        { "recording", new[] { "Registrando a versão aceita do contrato…", "Recording the accepted agreement version…", "Registrando la versión aceptada del contrato…" } },
        { "finished", new[] { "Instalação concluída", "Installation complete", "Instalación completada" } },
        { "launch", new[] { "Abrir configurações do Shoot", "Open Shoot settings", "Abrir la configuración de Shoot" } },
        { "finish", new[] { "Concluir", "Finish", "Finalizar" } },
        { "invalidFolder", new[] { "Informe um caminho completo para a pasta de instalação.", "Enter a full path for the installation folder.", "Introduce una ruta completa para la carpeta de instalación." } },
        { "conflict", new[] { "A pasta já contém arquivos com nomes usados pelo Shoot. Escolha outra pasta.", "This folder already contains files with names used by Shoot. Choose another folder.", "La carpeta ya contiene archivos con nombres que usa Shoot. Elige otra carpeta." } },
        { "failure", new[] { "Não foi possível instalar. Verifique se a pasta permite gravação e se o Shoot está fechado.", "Installation failed. Make sure the folder is writable and Shoot is closed.", "No se pudo instalar. Comprueba que la carpeta permita escritura y que Shoot esté cerrado." } },
        { "launchError", new[] { "O Shoot foi instalado, mas não abriu. Abra o Shoot.exe na pasta indicada.", "Shoot was installed but could not start. Open Shoot.exe in the displayed folder.", "Shoot se instaló, pero no se pudo iniciar. Abre Shoot.exe en la carpeta indicada." } }
    };

    public readonly string Code;
    public readonly string Name;
    private readonly int index;

    private InstallerLanguage(string code, string name, int index)
    {
        Code = code;
        Name = name;
        this.index = index;
    }

    public string Get(string key) { return Text[key][index]; }
}
