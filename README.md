# Control.ppt

[![Build](https://github.com/ilysamo/Control.ppt/actions/workflows/build.yml/badge.svg)](https://github.com/ilysamo/Control.ppt/actions/workflows/build.yml)
[![CodeQL](https://github.com/ilysamo/Control.ppt/actions/workflows/codeql.yml/badge.svg)](https://github.com/ilysamo/Control.ppt/actions/workflows/codeql.yml)
[![Segurança](https://img.shields.io/badge/seguran%C3%A7a-pol%C3%ADtica-informational)](SECURITY.md)
[![Versão](https://img.shields.io/github/v/release/ilysamo/Control.ppt?label=vers%C3%A3o)](https://github.com/ilysamo/Control.ppt/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ilysamo/Control.ppt/total?label=downloads&color=blue)](https://github.com/ilysamo/Control.ppt/releases)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-green)](LICENSE)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![PowerPoint 2007+](https://img.shields.io/badge/PowerPoint-2007%2B-B7472A)
![.NET Framework 4](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4)

[![Baixar o instalador](https://img.shields.io/badge/%E2%AC%87%20Baixar-Instalador-2ea44f?style=for-the-badge)](https://github.com/ilysamo/Control.ppt/releases/latest)
[![Baixar o zip](https://img.shields.io/badge/%E2%AC%87%20Baixar-Zip-1d4ed8?style=for-the-badge)](https://github.com/ilysamo/Control.ppt/releases/latest)

**Passe os slides do PowerPoint pelo celular.** Feito para as igrejas: use durante cultos, celebrações e eventos, sem depender do teclado, do mouse ou de controle remoto.

![Control.ppt: o celular controla o slide do telão](docs/img/banner.png)

O controle remoto comum funciona como um teclado: as teclas vão para a janela que estiver em foco. Se o operador clicou no OBS, no Holyrics ou no LouvorJA, o slide não passa. O Control.ppt fala **direto com o PowerPoint**, então o comando sempre chega na apresentação, seja qual for a janela aberta no computador.

## Recursos

- **Slide atual, anterior e próximo** na tela do celular, com imagens.
- **Avançar e voltar** pelos botões grandes ou deslizando o dedo sobre o slide.
- **Iniciar e encerrar** a apresentação, **tela preta** e **lista de todos os slides** para pular direto a um deles.
- **Ponteiro laser:** arraste o dedo sobre o slide ampliado e um ponto vermelho aparece no telão. Tem a opção de girar o slide para usar o celular deitado.
- **Sem app e sem internet:** o celular só precisa estar no mesmo Wi-Fi e abre uma página no navegador.
- **QR Code com o PIN embutido:** basta apontar a câmera e o celular entra direto.
- **Protegido por PIN** de 4 números, que pode ser trocado a qualquer momento.
- **Funciona com qualquer PowerPoint**, do Office 2007 ao Microsoft 365, com arquivos `.ppt` e `.pptx`.
- **Fica na bandeja do sistema**, perto do relógio, e pode iniciar junto com o Windows.
- **Tema claro ou escuro:** a janela segue o tema do Windows automaticamente.
- **Celular em pé ou deitado:** a página se ajusta a qualquer tamanho de tela.

![Telas do celular: controle, ponteiro e todos os slides](docs/img/celular.png)

![Janela do programa no computador, nos temas claro e escuro](docs/img/janela.png)

## Requisitos

| No computador | No celular |
|---|---|
| Windows 10 ou 11 | Qualquer navegador moderno (Chrome, Safari, Edge, Samsung Internet) |
| Microsoft PowerPoint (2007 ou mais novo) | Conectado no **mesmo Wi-Fi** do computador |
| .NET Framework 4.x (já vem no Windows 10/11) | Não precisa instalar nada |

## Instalação

Na página de **[Releases](https://github.com/ilysamo/Control.ppt/releases)** tem duas opções. As duas instalam a mesma coisa, no mesmo lugar. O número no nome do arquivo é a versão (por exemplo, `ControlPpt-1.3.0-Setup.exe`):

| | Para quem |
|---|---|
| **`ControlPpt-<versão>-Setup.exe`** (instalador) | O jeito mais fácil: abra e clique em **Avançar** até o fim. |
| **`ControlPpt-<versão>.zip`** | Para levar no pendrive ou testar sem instalar: o programa funciona direto do zip, e a instalação é feita pelo botão dentro dele. |

### Pelo instalador

1. Baixe e abra o `ControlPpt-<versão>-Setup.exe`. Se aparecer **"O Windows protegeu o computador"**, clique em **Mais informações → Executar assim mesmo**.
2. Confirme a permissão de administrador e clique em **Avançar** até **Concluir**. Pronto: o programa abre no final.

### Pelo zip

1. Baixe o `ControlPpt-<versão>.zip` e descompacte.
2. Dê dois cliques no `ControlPpt.exe`.
   - Se aparecer **"O Windows protegeu o computador"**, clique em **Mais informações → Executar assim mesmo**. O aviso aparece porque o programa não tem assinatura digital paga.
   - Outra saída: clique com o botão direito no `.exe` → **Propriedades** → marque **Desbloquear**. O aviso também não aparece se o arquivo for copiado por pendrive.
3. Na janela, clique em **"Instalar e liberar para o celular"** e confirme a permissão de administrador. Isso só precisa ser feito uma vez.

Nos dois casos, a instalação:
   - copia o programa para `C:\Program Files\Control.ppt`;
   - libera a porta **8765** no Windows e no Firewall, para o celular conseguir acessar;
   - cria o atalho **"Control.ppt - Slides pelo celular"** na Área de Trabalho e no Menu Iniciar;
   - registra o programa em **Configurações → Aplicativos**, para poder desinstalar.

### Alertas esperados

Os alertas abaixo são normais e não indicam problema:

| Quando | Alerta | O que fazer |
|---|---|---|
| Ao abrir o `.exe` ou o instalador | **"O Windows protegeu o computador"** (SmartScreen) | **Mais informações → Executar assim mesmo**. Aparece porque o programa não tem assinatura digital paga. Para evitar, copie o arquivo por pendrive ou marque **Desbloquear** nas Propriedades do `.exe`. |
| Ao abrir o `.exe` | Aviso do antivírus (alguns, como o Kaspersky), com nomes como *Trojan*, *HEUR…Generic* ou *ML* | Falso positivo por heurística: o programa abre uma porta de rede, libera o Firewall e recebe comandos do celular, e isso se parece com acesso remoto. Marque o arquivo como confiável (adicione uma exceção). O código é aberto e pode ser conferido aqui. |
| Na instalação | **"Deseja permitir que este aplicativo faça alterações?"** (UAC) | **Sim**. A permissão é necessária para liberar a porta e o firewall. |
| No celular | **"Não seguro"** ou cadeado riscado na barra de endereço | Normal: a página usa `http`, sem certificado. Não precisa fazer nada. |
| No celular (alguns navegadores) | Tela inteira com **"A conexão não é particular"** ou **"O site não é seguro"** | Toque em **Continuar para o site**, às vezes dentro de **Avançado** ou **Detalhes**. |

> É seguro: a comunicação fica só dentro da rede Wi-Fi local e é protegida pelo PIN. Nada passa pela internet.

### Conferir se o download é original

Nas notas de cada [release](https://github.com/ilysamo/Control.ppt/releases/latest), na seção **Verificação**, você encontra:

- **SHA-256:** a "impressão digital" dos arquivos. Para comparar com o arquivo que você baixou, rode no PowerShell `Get-FileHash` seguido do nome do arquivo, por exemplo `Get-FileHash ControlPpt-1.3.0.zip`.
- **Procedência:** os arquivos são compilados pelo próprio GitHub a partir deste código, sem passar pelo computador de ninguém. Quem tem o [GitHub CLI](https://cli.github.com/) pode conferir com `gh attestation verify ControlPpt-1.3.0.zip --repo ilysamo/Control.ppt`.

Encontrou uma falha de segurança? Veja como avisar em [SECURITY.md](SECURITY.md).

**Atualizar:** rode o instalador novo, ou abra o `ControlPpt.exe` novo do zip: ele percebe que já existe uma versão instalada e oferece a atualização.

**Desinstalar:** **Configurações → Aplicativos → Control.ppt → Desinstalar**.

### Opções

As opções ficam na janela do programa e são gravadas. Pare o mouse no **ⓘ** de cada uma para ver a explicação.

| Opção | O que faz |
|---|---|
| **Iniciar Oculto** | Inicia na bandeja do sistema sem abrir a janela (liga junto o ícone na bandeja). |
| **Iniciar na Inicialização** | Inicia automaticamente quando você faz login no computador. |
| **Mostrar ícone na bandeja** | Mostra o ícone perto do relógio, no lugar do botão na barra de tarefas. Minimizar ou fechar a janela mantém o programa ligado ali. |

## Como usar no culto

1. Abra a apresentação no PowerPoint. Se aparecer a faixa amarela **"Modo de Exibição Protegido"**, clique em **Habilitar Edição**.
2. No celular do apresentador, **aponte a câmera para o QR Code** da janela do programa. Outra opção: clique com o botão direito no ícone da bandeja → **Mostrar QR Code**. Também dá para digitar o endereço e o PIN que aparecem na janela.
3. Toque em **▶ Iniciar** ou inicie a apresentação no próprio computador.
4. Use **Avançar** e **Voltar**, toque nas miniaturas para pular, deslize o dedo no slide, use **Tela preta** e **Todos** para ver a lista.
5. **Ponteiro:** toque em **Ponteiro**, encoste e arraste o dedo sobre o slide. O ponto vermelho acompanha no telão. **⟳ Girar** vira o slide para usar o celular deitado.

> Dica: um teclado ou controle Bluetooth pareado **no celular** também funciona com a página aberta. Use seta direita, Page Down ou espaço para avançar, seta esquerda ou Page Up para voltar e **B** para tela preta.

### Bandeja do sistema

- Com **"Mostrar ícone na bandeja"** ligado, minimizar ou fechar a janela mantém o programa ligado na bandeja.
- O botão direito no ícone tem: **Abrir**, **Mostrar QR Code**, **Sobre** e **Finalizar**.
- O botão **Sair** da janela fecha o programa de vez.
- Se o programa já estiver aberto, clicar no atalho de novo traz a janela para a frente.

## Problemas comuns

| Problema | Solução |
|---|---|
| O celular não abre a página | Confira se o celular está no mesmo Wi-Fi e tente os outros endereços mostrados na janela. Redes Wi-Fi de **convidados** costumam isolar os aparelhos entre si. Antivírus com firewall próprio (Avast, Kaspersky…) pode bloquear: libere a porta TCP **8765**. |
| "PowerPoint não respondeu" | Feche as caixas de diálogo abertas no PowerPoint. |
| O slide mudou, mas a imagem está antiga | No celular: **Todos → Atualizar imagens**. |
| O ponteiro não aparece no telão | A apresentação precisa estar em andamento (modo apresentação). |

## Compilação

O projeto **não precisa de Visual Studio nem de nenhuma instalação extra**. Ele é compilado com o compilador C# (`csc.exe`) do .NET Framework 4, que já vem no Windows.

```powershell
git clone https://github.com/ilysamo/Control.ppt.git
cd Control.ppt
powershell -ExecutionPolicy Bypass -File build.ps1
```

O script:

1. gera o ícone `src/app.ico`;
2. compila todos os `src/*.cs` em **`dist/ControlPpt.exe`**, com a página do celular (`src/web/index.html`) embutida como recurso;
3. cria **`dist/ControlPpt-<versão>.zip`** com o `.exe`, o `LEIA-ME.txt` e as licenças, pronto para distribuir;
4. se o [Inno Setup 6](https://jrsoftware.org/isinfo.php) estiver instalado, gera o instalador **`dist/ControlPpt-<versão>-Setup.exe`** (veja abaixo).

O passo 4 é opcional: sem o Inno Setup, o script avisa e gera só o `.exe` e o zip. Na compilação automática do GitHub o instalador sai sempre.

### Instalador (Inno Setup)

O instalador é gerado pelo [Inno Setup](https://jrsoftware.org/isinfo.php), um criador de instaladores gratuito e de código aberto. O script fica em [`installer/ControlPpt.iss`](installer/ControlPpt.iss).

**Para gerar no seu computador:**

1. Instale o Inno Setup 6: baixe em [jrsoftware.org](https://jrsoftware.org/isdl.php) ou rode `winget install JRSoftware.InnoSetup`.
2. Rode o `build.ps1` normalmente. Ele encontra o Inno Setup sozinho e gera `dist\ControlPpt-<versão>-Setup.exe`.

Para gerar só o instalador, depois de já ter rodado o `build.ps1` uma vez:

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" /DAppVersion=1.3.0 installer\ControlPpt.iss
```

**O que o instalador faz** (o mesmo que o botão "Instalar e liberar para o celular" do zip):

| Etapa | Detalhe |
|---|---|
| Fecha o Control.ppt aberto | Para poder trocar o arquivo numa atualização. |
| Copia os arquivos | `ControlPpt.exe`, `LEIA-ME.txt` e as licenças para `C:\Program Files\Control.ppt`. |
| Libera a porta 8765 | `netsh http add urlacl` para "Todos" (pela SID, funciona em Windows de qualquer idioma). |
| Libera o Firewall | Regra **Control.ppt** de entrada para TCP 8765, em todos os perfis de rede. |
| Cria os atalhos | **Control.ppt - Slides pelo celular** na Área de Trabalho e no Menu Iniciar, para todos os usuários. |
| Abre o programa | Na última tela, com o usuário que está logado (sem permissão de administrador). |

**Ao desinstalar** (Configurações → Aplicativos), ele remove a liberação da porta, a regra do Firewall, os atalhos, a opção "Iniciar na Inicialização" e o cache de imagens dos slides.

**Convivência com a instalação pelo zip:** os dois instalam na mesma pasta. Se o computador já tinha o Control.ppt instalado pelo zip, o instalador assume a instalação, e o programa continua aparecendo uma vez só em **Aplicativos**. O contrário também funciona: o `ControlPpt.exe` do zip atualiza uma instalação feita pelo instalador.

Ao mudar o script, mantenha o `AppId=ControlPpt`. É por ele que o Windows reconhece as atualizações, e o programa usa esse nome para saber se foi instalado pelo instalador.

### Compilação automática (GitHub Actions)

A cada envio para a branch `main`, o GitHub compila o projeto num Windows da nuvem ([`.github/workflows/build.yml`](.github/workflows/build.yml)). Antes de compilar, ele instala o Inno Setup na máquina da nuvem, então o instalador sai sempre. O selo **Build** no topo desta página mostra se a última compilação deu certo, e o zip e o instalador gerados ficam disponíveis na aba **Actions**.

**Para publicar uma versão nova:** mude o número da versão em `src/Program.cs` (`Version`) e em `src/AssemblyInfo.cs`, faça o commit e envie (**Push origin**). Se ainda não existe release para esse número, a compilação cria a release `v<versão>` sozinha, com o `ControlPpt-<versão>-Setup.exe` e o `ControlPpt-<versão>.zip` anexados e as instruções de instalação. Os envios que não mudam a versão só compilam, sem gerar release.

### Compilar com a ajuda de uma IA

Se você não tem costume de usar o terminal, uma IA de programação pode compilar o projeto para você. Use uma ferramenta que **roda comandos no seu computador** (um "agente"). Por exemplo:

| Ferramenta | Onde roda |
|---|---|
| **Claude Code** (Anthropic) | Terminal, app desktop ou extensão do VS Code |
| **GitHub Copilot** (modo agente) | VS Code |
| **Codex** (OpenAI) | Terminal ou extensão do VS Code |
| **Gemini CLI** (Google) | Terminal |
| **Cursor** | Editor próprio (baseado no VS Code) |

> Os chats no navegador (ChatGPT, Claude.ai, Gemini) **não conseguem rodar nada no seu computador**. Eles só explicam o passo a passo, e você executa os comandos.

**Passo a passo:**

1. **Baixe o projeto:** na página do repositório, clique em **Code → Download ZIP** e extraia o zip numa pasta, por exemplo `C:\Projetos\Control.ppt`. Quem usa Git pode fazer `git clone`.
2. **Abra essa pasta na ferramenta de IA:** no VS Code ou no Cursor, use **File → Open Folder**. Num terminal, entre na pasta com `cd` e inicie a ferramenta ali.
3. **Cole o pedido abaixo:**

```text
Este é o projeto Control.ppt (C# com .NET Framework 4, para Windows).
Compile o projeto executando, nesta pasta:
    powershell -ExecutionPolicy Bypass -File build.ps1
Não instale nada (nem Visual Studio, nem .NET SDK, nem pacotes NuGet):
o build usa o compilador csc.exe que já vem no Windows.
Se der erro, me mostre a mensagem, explique a causa e corrija só o necessário.
No final, confirme que foram gerados dist\ControlPpt.exe e o zip dist\ControlPpt-<versão>.zip.
```

4. **Aprove os comandos:** a ferramenta vai pedir permissão antes de executar. Leia o que ela quer rodar e aprove. O build só precisa do `build.ps1`.
5. **Pegue o resultado:** o programa fica em `dist\ControlPpt.exe`, e o pacote para levar à igreja em `dist\ControlPpt-<versão>.zip`.

**Também dá para pedir mudanças.** Por exemplo: *"mude a porta 8765 para 9000 e compile de novo"* ou *"troque o texto do botão Avançar para Próximo"*. Depois de qualquer mudança, peça para a IA rodar o `build.ps1` de novo.

### Estrutura

```
src/
  Program.cs      ponto de entrada, instância única, instalar/desinstalar/atualizar
  MainForm.cs     janela principal, opções e ícone na bandeja
  Ppt.cs          comunicação com o PowerPoint (COM), estado e imagens dos slides
  WebServer.cs    API para o celular na porta 8765 (HttpListener no zip/instalador)
  TcpHttp.cs      servidor HTTP/WebSocket próprio, para um futuro pacote da Microsoft Store
  AppPackage.cs   detecta se está rodando como pacote da Store
  Pointer.cs      ponto vermelho do ponteiro sobre o telão
  Setup.cs        instalação (pasta, porta, firewall, atalhos, desinstalador)
  Settings.cs     PIN e opções gravadas
  Theme.cs        tema claro/escuro do Windows
  QrCode.cs       gerador de QR Code (sem bibliotecas externas)
  AboutForm.cs    janela "Sobre"
  github.png      ícone do GitHub usado no "Sobre"
  web/index.html  página do celular
installer/        script do instalador (Inno Setup)
msix/             manifesto de um futuro pacote da Microsoft Store (não é gerado hoje)
build.ps1         script de compilação
LEIA-ME.txt       guia rápido que vai junto no zip
```

### Como funciona

- O programa se conecta ao PowerPoint que já está aberto pela **automação COM** do Office. Por isso funciona com qualquer versão, sem plug-in.
- Um servidor HTTP embutido (`HttpListener`) serve a página do celular e uma API pequena (`/api/state`, `/api/cmd`, `/api/slide`…). Todas as chamadas exigem o PIN.
- As imagens dos slides são exportadas pelo próprio PowerPoint e guardadas em cache, em `%LOCALAPPDATA%\ControlPpt\cache`.
- O ponteiro usa WebSocket para ter baixa latência e desenha uma janela redonda transparente por cima do telão. Ele respeita a escala de DPI de cada monitor.

### Segurança

A comunicação é por HTTP simples dentro da rede local, protegida pelo PIN. Use em redes de confiança, como a rede da igreja. Se desconfiar de alguém, troque o PIN na janela do programa.

O código é analisado pelo [CodeQL](https://github.com/ilysamo/Control.ppt/security/code-scanning) a cada envio. Os detalhes e o jeito de avisar sobre falhas estão em [SECURITY.md](SECURITY.md).

## Créditos

O Control.ppt **não usa bibliotecas de terceiros**: o servidor, o WebSocket e o gerador de QR Code são código próprio, feito só com o que já vem no Windows. Agradecimentos a quem tornou o resto possível:

| | Uso no projeto | Licença |
|---|---|---|
| [.NET Framework](https://dotnet.microsoft.com/) e Microsoft PowerPoint | Base do programa e automação dos slides (Microsoft) | Componentes do Windows e do Office |
| [Inno Setup](https://jrsoftware.org/isinfo.php) | Gera o instalador `ControlPpt-<versão>-Setup.exe` (Jordan Russell e Martijn Laan) | [Licença do Inno Setup](https://jrsoftware.org/files/is/license.txt), software livre |
| [GitHub Actions](https://github.com/features/actions): [checkout](https://github.com/actions/checkout), [upload-artifact](https://github.com/actions/upload-artifact), [attest-build-provenance](https://github.com/actions/attest-build-provenance), [action-gh-release](https://github.com/softprops/action-gh-release), [CodeQL](https://github.com/github/codeql-action) | Compilação automática, releases e análise de segurança | MIT |
| [Shields.io](https://shields.io/) | Selos deste README | CC0 |

*QR Code* é marca registrada da DENSO WAVE INCORPORATED. O logotipo do GitHub é marca da GitHub, Inc. PowerPoint é marca da Microsoft Corporation.

## Licença

Distribuído sob a **[Licença MIT](LICENSE)**: pode usar, copiar, modificar e distribuir livremente, inclusive em outras igrejas e projetos, desde que mantenha o aviso de copyright. O software é fornecido "como está", sem garantias.

Tradução para o português: [LICENSE.pt-BR.txt](LICENSE.pt-BR.txt). O texto oficial é o original em inglês.

---

Criado por **Anderson Oliveira** • Feito para as igrejas.
