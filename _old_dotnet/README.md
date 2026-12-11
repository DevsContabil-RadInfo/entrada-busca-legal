# Validação Fiscal de Itens — Busca.Legal (WPF / .NET 8)

Módulo isolado que lê os itens de uma nota de entrada do RAD, envia à API Busca.Legal (`t2_direto`)
e mostra o retorno item a item (ICMS, IPI, PIS/COFINS, NCM, Reforma Tributária, JSON) para conferência.
O visual replica o design system do projeto web `api-busca-legal` (ver `Theme/BuscaLegalTheme.xaml`).

## Rodar

```powershell
dotnet run --project EntradaBuscaLegal.csproj
```

Por padrão abre em **modo demonstração** (dados fictícios, sem banco nem token).

## Configurar (appsettings.json)

| Chave | Uso |
|---|---|
| `ModoDemonstracao` | `false` para usar banco e API reais |
| `ConnectionStrings:Rad` | SQL Server do RAD (somente leitura: `parametro2`, `Entradas`, `ItensEntrada`, `Produtos`, `TabelaNCM`, `Fornecedores`, `Parametros`) |
| `BancoBuscaLegal` | banco da tabela `BL_CHAVE_API` (padrão `DB_BUSCALEGAL_Sintegra`, mesmo servidor da conexão) |
| `BuscaLegal:Token` / `BuscaLegal:Ambiente` | opcional: chave usada só enquanto nenhuma for escolhida na engrenagem |
| `BuscaLegal:TimeoutSegundos` | tempo limite por chamada (padrão 30) |
| `BuscaLegal:ConsultasSimultaneas` | chamadas em paralelo (padrão 4) |

## Chave de API (engrenagem ⚙)

A engrenagem no cabeçalho abre o modal **Configurações**:
- **Salvar** grava o token em `BL_CHAVE_API` (Ambiente 1 = produção, 2 = homologação; se já existir, reaproveita) e passa a usá-lo.
- **Ver chaves** lista as chaves cadastradas (token mascarado); **Usar** seleciona uma.

O ambiente da chave define a URL da API. Só o `IdToken` escolhido é lembrado entre execuções,
em `%LocalAppData%\EntradaBuscaLegal\preferencias.json` (o token nunca é gravado fora do banco).

## Fluxo

1. Escolha a loja e digite o número da NF ou o código da entrada (Enter carrega os itens, o fornecedor e as UFs).
2. Confira os parâmetros (UF origem/destino, Entrada/Saída, Natureza, Remetente, Destinatário, Finalidade).
   Padrões: Entrada, natureza 121, remetente 2 — Atacadista; destinatário vem do parâmetro SEGMENTO BUSCA.LEGAL da loja.
3. **Validar na Busca.Legal** → uma chamada **por item** (`consulta = 3`, `autoconfig = 1`), com NCM, origem e descrição do item;
   `cean` recebe o Barra1 quando ele tem formato de GTIN (8/12/13/14 dígitos). Cada chamada consome créditos da Busca.Legal.
4. Selecione cada item, confira as abas e clique **Marcar como validado** (avança para o próximo pendente).

## Abertura pelo launcher Delphi (nota fixa)

A pasta `Launcher\` tem o código de um executável Delphi que abre esta tela já fixa em uma nota:

| Arquivo | O que é |
|---|---|
| `AbrirValidacaoFiscal.dpr` | Programa Delphi (sem formulário, sem VCL). Abra no Delphi, compile e gere o `AbrirValidacaoFiscal.exe`. |
| `ValidacaoFiscal.ini` | Modelo da configuração: banco, credenciais, loja e nota. Fica ao lado do launcher. |

**Como fica a pasta de instalação:**

```
AbrirValidacaoFiscal.exe   (gerado no Delphi)
ValidacaoFiscal.ini        (preenchido com o banco do cliente)
EntradaBuscaLegal.exe      (arquivo único, já com o .NET: pasta Distribuicao\)
```

**Chamada:**

- `AbrirValidacaoFiscal.exe` abre a loja e a nota do `[Nota]` do INI.
- `AbrirValidacaoFiscal.exe 1 1457` abre a loja 1 e a nota 1457, sobrepondo o INI (ideal para o ERP chamar).
- `AbrirValidacaoFiscal.exe /ini:C:\config\vf.ini 1 1457` usa outro INI.

O launcher confere o INI e o caminho do executável e roda
`EntradaBuscaLegal.exe --ini "<INI>" --loja <loja> --nota <nota>`. **A senha não vai na linha de comando**
(ela ficaria visível na lista de processos): o app lê o `[Banco]` direto do INI. Com `AguardarFechar=1`, o launcher
só termina quando a tela é fechada e devolve o código de saída do app.

**No app:** a conexão do INI tem prioridade sobre o `appsettings.json` (Usuario vazio = autenticação do Windows).
Loja e nota ficam travadas, o botão de busca some e a nota carrega sozinha. Os parâmetros da consulta e o envio
funcionam normalmente. `NumeroNota` aceita o número da NF ou o código da entrada, como na busca manual.
O INI pode estar em ANSI (padrão do `TIniFile`) ou UTF-8.

**Atenção:** a senha fica em texto puro no INI. Restrinja o acesso à pasta (permissão NTFS) ou use autenticação do
Windows. O `Distribuicao\EntradaBuscaLegal.exe` já sai autocontido (não precisa do .NET na máquina) e **sem**
`appsettings.json` (a conexão vem do INI). Para gerar de novo:
`dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o Distribuicao`
e apague o `appsettings.json` que o publish copia para lá (ele tem as credenciais desta máquina).

## Fonte

A tela usa a **Inter 4.1** (Regular, Medium, SemiBold e Bold), embutida no executável a partir de `Fonts\*.ttf`
(licença SIL OFL 1.1 em `Fonts\LICENSE.txt`); não é preciso instalar nada na máquina do cliente. O recurso `BL.Font`
do tema aponta para ela, com Segoe UI como reserva. Só o visualizador da aba JSON usa fonte monoespaçada.

## Comparativo sistema × Busca.Legal (aba "Reforma Tributária")

Só **NCM** e **Reforma** contam como divergência. ICMS, IPI e PIS/COFINS não são comparados: no RAD cada tipo de
cliente tem um cadastro diferente, então não existe um valor único para conferir com a API.

| Campo | Sistema (RAD) | Busca.Legal |
|---|---|---|
| NCM | `TabelaNCM.NCM` do produto | `regra_atual.NCM` |
| IBS/CBS · CST | `TabRTImpostoPerfil.CST` / `DescCST` do perfil padrão (`Padrao = 'S'`) da loja, via `TabRTPerfilImposto` | `cst` de IBS UF / CBS / IBS Mun |
| cClassTrib | `RIGHT(TabRTImposto.Descricao, 6)` via `Produtos.IDImpostoRT` | `cClassTrib` de IBS UF / CBS / IBS Mun |

Os três aparecem em destaque no topo da aba Reforma Tributária (código e descrição de cada lado), com a situação
**Conforme**, **Divergente**, **Sem cadastro** (conta como divergência) ou **Sem retorno**. O status do item no grid
mostra o número de divergências; os detalhes completos da regra vêm logo abaixo dos cards.

## Histórico (BL_JSON_ENTRADAS)

- Todo item enviado à Busca.Legal gera **um registro novo** em `DB_BUSCALEGAL_Sintegra.dbo.BL_JSON_ENTRADAS`
  (loja, cód. entrada, item, produto, NCM, chave usada, ambiente, status HTTP, erro, créditos, JSON de envio e de retorno).
  Consultar de novo **não substitui** nada: só cria outro `Id`.
- O token nunca é gravado: no `JsonEnvio` e no `JsonRetorno` (que ecoa o token em `param`) ele vira `***`; a chave fica em `IdToken`.
- Ao abrir uma nota já consultada, cada item mostra o **último registro** gravado (com data e número do registro).
- **Marcar como validado** grava `Validado`, `DataValidacao` e `UsuarioValidacao` (usuário do Windows) nesse último registro.
- Se o usuário cancelar no meio, os itens que já tinham voltado da API são gravados mesmo assim.

Regras herdadas do projeto web: `consulta = 3`, `data_calculo = hoje`, `finalidade` só é enviada quando Entrada/Saída = Entrada,
a origem é enviada item a item (`ItensEntrada.OrigemMercadoria`; vazia = 0).

## Integrar em outro sistema WPF

```csharp
// janela própria
EntradaBuscaLegal.ValidacaoFiscalModulo.AbrirJanela();

// ou embutir o UserControl
var vm = EntradaBuscaLegal.ValidacaoFiscalModulo.CriarViewModel(EntradaBuscaLegal.AppSettings.Carregar());
var view = new EntradaBuscaLegal.Views.ValidacaoFiscalView { DataContext = vm };
await vm.InicializarAsync();
```
