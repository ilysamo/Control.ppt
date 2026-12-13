# Política de segurança

## Versões com suporte

As correções de segurança saem sempre na **versão mais recente**, publicada em [Releases](https://github.com/ilysamo/Control.ppt/releases/latest). Para atualizar, baixe o zip novo e abra o `ControlPpt.exe`: ele oferece a atualização da versão instalada.

## Como avisar sobre uma falha

**Não abra uma issue pública** para falhas de segurança.

Use o aviso privado do GitHub: aba **[Security](https://github.com/ilysamo/Control.ppt/security)** → **Report a vulnerability**. Só os mantenedores veem a mensagem.

Se possível, inclua:

- a versão do Control.ppt, do Windows e do Office;
- o passo a passo para reproduzir;
- o que um atacante conseguiria fazer.

Respondemos assim que possível, normalmente em poucos dias. Depois da correção publicada, quem avisou recebe o crédito nas notas da versão, se quiser.

## Como o Control.ppt funciona (para avaliar o risco)

- O programa abre um servidor **HTTP sem criptografia** na porta **8765**, feito para a **rede local** (o Wi-Fi da igreja). Ele não se conecta à internet nem envia dados para fora.
- Todas as chamadas exigem um **PIN de 4 números**, que pode ser trocado na janela. Um PIN errado atrasa a resposta, para dificultar tentativas em sequência.
- O instalador libera a porta 8765 no Windows e no Firewall (perfil "qualquer rede") e grava o programa em `C:\Program Files\Control.ppt`.
- O programa só controla o PowerPoint: avançar, voltar, ir para um slide, tela preta, iniciar/encerrar a apresentação e mostrar o ponteiro. Ele não abre, grava nem apaga arquivos do usuário. As imagens dos slides ficam num cache em `%LOCALAPPDATA%\ControlPpt\cache`.

### Limitações conhecidas (por projeto)

- Como a comunicação é HTTP, alguém **na mesma rede** que capture o tráfego pode ver o PIN e as imagens dos slides. Use em redes de confiança e troque o PIN se desconfiar de alguém.
- O executável **não tem assinatura digital**, por isso o Windows mostra o aviso do SmartScreen. Para conferir se o arquivo é original, veja o SHA-256 e a procedência da compilação nas notas de cada release.
- Alguns antivírus podem acusar o programa por **heurística** (nomes como *HEUR*, *Generic* ou *ML*). É falso positivo: abrir uma porta de rede, liberar o Firewall e receber comandos de outro aparelho se parece com acesso remoto para esses sistemas. O código é aberto e compilado pelo próprio GitHub, então qualquer pessoa pode conferir o que ele faz.

Relatos sobre essas limitações são bem-vindos se mostrarem um risco maior do que o descrito aqui.
