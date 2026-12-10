unit uAbrirValidacaoFiscal;

{ Abre a tela "Validação Fiscal de Itens" (EntradaBuscaLegal.exe) já fixa na nota,
  de dentro do sistema RAD — mesmo comportamento do AbrirValidacaoFiscal.dpr.

    AbrirValidacaoFiscal(1, '145708');

  O EntradaBuscaLegal.exe é chamado assim:
    EntradaBuscaLegal.exe --ini "<ValidacaoFiscal.ini>" --loja 1 --nota 145708

  As credenciais do banco ficam só no INI (seção [Banco]); não vão na linha de
  comando, que fica visível na lista de processos. }

interface

/// Abre a validação fiscal da nota. Retorna False (e mostra a mensagem) se algo faltar.
/// AExecutavel / AIni vazios = EntradaBuscaLegal.exe e ValidacaoFiscal.ini na pasta do sistema.
function AbrirValidacaoFiscal(ACodLoja: Integer; const ANumeroNota: string;
  const AExecutavel: string = ''; const AIni: string = ''): Boolean;

implementation

uses
  Winapi.Windows, Winapi.ShellAPI, System.SysUtils, System.IniFiles, Vcl.Forms, Vcl.Dialogs;

const
  EXE_PADRAO = 'EntradaBuscaLegal.exe';
  INI_PADRAO = 'ValidacaoFiscal.ini';

function Aspas(const AValor: string): string;
begin
  Result := '"' + AValor + '"';
end;

function AbrirValidacaoFiscal(ACodLoja: Integer; const ANumeroNota, AExecutavel, AIni: string): Boolean;
var
  PastaSistema, Executavel, CaminhoIni, Nota, Argumentos: string;
  Ini: TIniFile;
  Info: TShellExecuteInfo;
begin
  Result := False;
  PastaSistema := ExtractFilePath(Application.ExeName);

  Executavel := AExecutavel;
  if Executavel = '' then Executavel := PastaSistema + EXE_PADRAO;
  CaminhoIni := AIni;
  if CaminhoIni = '' then CaminhoIni := PastaSistema + INI_PADRAO;
  Executavel := ExpandFileName(Executavel);
  CaminhoIni := ExpandFileName(CaminhoIni);
  Nota := Trim(ANumeroNota);

  if ACodLoja <= 0 then
  begin
    MessageDlg('Loja inválida.', mtError, [mbOK], 0);
    Exit;
  end;
  if (Nota = '') or (Pos('"', Nota) > 0) or (Pos(' ', Nota) > 0) then
  begin
    MessageDlg('Informe o número da nota de entrada.', mtError, [mbOK], 0);
    Exit;
  end;
  if not FileExists(Executavel) then
  begin
    MessageDlg('Validação Fiscal não encontrada:' + sLineBreak + Executavel, mtError, [mbOK], 0);
    Exit;
  end;
  if not FileExists(CaminhoIni) then
  begin
    MessageDlg('Arquivo de configuração não encontrado:' + sLineBreak + CaminhoIni, mtError, [mbOK], 0);
    Exit;
  end;

  Ini := TIniFile.Create(CaminhoIni);
  try
    if (Trim(Ini.ReadString('Banco', 'Servidor', '')) = '') or (Trim(Ini.ReadString('Banco', 'Banco', '')) = '') then
    begin
      MessageDlg('Informe Servidor e Banco na seção [Banco] de:' + sLineBreak + CaminhoIni, mtError, [mbOK], 0);
      Exit;
    end;
  finally
    Ini.Free;
  end;

  Argumentos := '--ini ' + Aspas(CaminhoIni) + ' --loja ' + IntToStr(ACodLoja) + ' --nota ' + Aspas(Nota);

  FillChar(Info, SizeOf(Info), 0);
  Info.cbSize := SizeOf(Info);
  Info.Wnd := Application.Handle;
  Info.lpVerb := 'open';
  Info.lpFile := PChar(Executavel);
  Info.lpParameters := PChar(Argumentos);
  Info.lpDirectory := PChar(ExtractFilePath(Executavel));
  Info.nShow := SW_SHOWNORMAL;

  Result := ShellExecuteEx(@Info);
  if not Result then
    MessageDlg('Não foi possível abrir a Validação Fiscal:' + sLineBreak + SysErrorMessage(GetLastError),
      mtError, [mbOK], 0);
end;

end.
