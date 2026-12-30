# Shoot

Utilitário de captura de tela para Windows, em C# com Windows Forms.

## Compilação

Compile com o PowerShell na pasta do código-fonte.

```powershell
.\Build.ps1 -Test
```

O script usa o compilador do .NET Framework disponível no Windows e gera `bin\Shoot.exe`. A opção `-Test` verifica o recorte e a gravação em PNG. Para escolher outro destino, use `-OutputPath`.

Para gerar o instalador com o aplicativo e os contratos nos três idiomas incorporados, execute `.\Build-Installer.ps1`. O arquivo gerado fica em `bin\Shoot-Setup.exe`. Por padrão, a instalação usa a pasta `C:\Program Files (x86)\Shoot` e grava nela uma cópia do contrato e o registro local do aceite. Na tela de conclusão, a opção de abrir as configurações do Shoot vem marcada.

## Estrutura

- `App/` contém a inicialização, a instância única, o idioma e as preferências.
- `Capture/` contém a seleção, as ferramentas, o texto, o histórico de edição, a paleta, a exportação de imagens e a gravação de vídeo e áudio.
- `Dialogs/` contém o seletor de cores nativo e a escolha de áudio.
- `Windows/` contém as configurações, os controles visuais, as sombras e o print fixado.
- `Assets/` contém o ícone incorporado ao executável.
- `Installer/` contém o assistente de instalação e os contratos de licença.

As preferências e a paleta usam o diretório `%LOCALAPPDATA%\MeuPrint` para preservar a compatibilidade com as versões anteriores.
