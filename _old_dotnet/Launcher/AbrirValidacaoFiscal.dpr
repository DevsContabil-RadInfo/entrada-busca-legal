program AbrirValidacaoFiscal;

{ Launcher da tela "Validação Fiscal de Itens" (EntradaBuscaLegal.exe).

  Lê o ValidacaoFiscal.ini (ao lado deste executável ou o informado em /ini:caminho),
  confere banco, loja e nota, e abre o EntradaBuscaLegal.exe já fixo na nota:

    EntradaBuscaLegal.exe --ini "C:\...\ValidacaoFiscal.ini" --loja 1 --nota 1457

  As credenciais do banco NÃO vão na linha de comando (ficariam visíveis na lista de
  processos): o EntradaBuscaLegal.exe lê a seção [Banco] direto do mesmo INI.

  Uso:
    AbrirValidacaoFiscal.exe                      -> loja e nota do INI ([Nota])
    AbrirValidacaoFiscal.exe 1 1457               -> loja 1, nota 1457 (sobrepõe o INI)
    AbrirValidacaoFiscal.exe /ini:C:\cfg\vf.ini 1 1457

  Código de saída: 0 = aberto (ou, com AguardarFechar=1, o código do próprio app); 1 = erro. }

{$APPTYPE GUI}

uses
  Windows,
  ShellAPI,
  SysUtils,
  IniFiles;

const
  TITULO = 'Validação Fiscal — Busca.Legal';
  INI_PADRAO = 'ValidacaoFiscal.ini';

procedure MostrarErro(const AMensagem: string);
begin
  MessageBox(0, PChar(AMensagem), PChar(TITULO), MB_OK or MB_ICONERROR);
end;

function Aspas(const AValor: string): string;
begin
  Result := '"' + AValor + '"';
end;

function CaminhoAbsoluto(const ABase, ACaminho: string): string;
begin
  { Relativo (sem unidade e sem \\servidor) = relativo à pasta do INI. }
  if (Pos(':', ACaminho) = 0) and (Copy(ACaminho, 1, 2) <> '\\') then
    Result := ExpandFileName(IncludeTrailingPathDelimiter(ABase) + ACaminho)
  else
    Result := ExpandFileName(ACaminho);
end;

function ValorSeguro(const AValor: string): Boolean;
begin
  { Loja e nota vão como argumento: sem aspas nem espaços. }
  Result := (AValor <> '') and (Pos('"', AValor) = 0) and (Pos(' ', AValor) = 0);
end;

var
  I: Integer;
  Param, CaminhoIni, Executavel, Servidor, Banco, CodLoja, NumeroNota, Argumentos: string;
  Posicionais: array of string;
  Aguardar: Boolean;
  Ini: TIniFile;
  Info: TShellExecuteInfo;
  Codigo: DWORD;
begin
  ExitCode := 1;
  CaminhoIni := ExtractFilePath(ParamStr(0)) + INI_PADRAO;
  SetLength(Posicionais, 0);

  for I := 1 to ParamCount do
  begin
    Param := ParamStr(I);
    if SameText(Copy(Param, 1, 5), '/ini:') or SameText(Copy(Param, 1, 5), '-ini:') then
      CaminhoIni := Copy(Param, 6, MaxInt)
    else
    begin
      SetLength(Posicionais, Length(Posicionais) + 1);
      Posicionais[High(Posicionais)] := Trim(Param);
    end;
  end;

  { TIniFile sem caminho completo procura na pasta do Windows: sempre expandir. }
  CaminhoIni := ExpandFileName(CaminhoIni);
  if not FileExists(CaminhoIni) then
  begin
    MostrarErro('Arquivo de configuração não encontrado:' + sLineBreak + CaminhoIni);
    Exit;
  end;

  Ini := TIniFile.Create(CaminhoIni);
  try
    Executavel := Trim(Ini.ReadString('Aplicativo', 'Executavel', 'EntradaBuscaLegal.exe'));
    Aguardar := Ini.ReadBool('Aplicativo', 'AguardarFechar', False);
    Servidor := Trim(Ini.ReadString('Banco', 'Servidor', ''));
    Banco := Trim(Ini.ReadString('Banco', 'Banco', ''));
    CodLoja := Trim(Ini.ReadString('Nota', 'CodLoja', ''));
    NumeroNota := Trim(Ini.ReadString('Nota', 'NumeroNota', ''));
  finally
    Ini.Free;
  end;

  { Parâmetros da linha de comando sobrepõem o [Nota] do INI. }
  if Length(Posicionais) >= 1 then CodLoja := Posicionais[0];
  if Length(Posicionais) >= 2 then NumeroNota := Posicionais[1];

  if (Servidor = '') or (Banco = '') then
  begin
    MostrarErro('Informe Servidor e Banco na seção [Banco] de:' + sLineBreak + CaminhoIni);
    Exit;
  end;
  if not ValorSeguro(CodLoja) then
  begin
    MostrarErro('Informe a loja (CodLoja) na seção [Nota] do INI ou como 1º parâmetro.');
    Exit;
  end;
  if not ValorSeguro(NumeroNota) then
  begin
    MostrarErro('Informe o número da nota (NumeroNota) na seção [Nota] do INI ou como 2º parâmetro.');
    Exit;
  end;

  Executavel := CaminhoAbsoluto(ExtractFilePath(CaminhoIni), Executavel);
  if not FileExists(Executavel) then
  begin
    MostrarErro('Executável da Validação Fiscal não encontrado:' + sLineBreak + Executavel + sLineBreak + sLineBreak +
      'Ajuste [Aplicativo] Executavel em ' + CaminhoIni);
    Exit;
  end;

  Argumentos := '--ini ' + Aspas(CaminhoIni) + ' --loja ' + Aspas(CodLoja) + ' --nota ' + Aspas(NumeroNota);

  FillChar(Info, SizeOf(Info), 0);
  Info.cbSize := SizeOf(Info);
  Info.fMask := SEE_MASK_NOCLOSEPROCESS;
  Info.lpVerb := 'open';
  Info.lpFile := PChar(Executavel);
  Info.lpParameters := PChar(Argumentos);
  Info.lpDirectory := PChar(ExtractFilePath(Executavel));
  Info.nShow := SW_SHOWNORMAL;

  if not ShellExecuteEx(@Info) then
  begin
    MostrarErro('Não foi possível abrir ' + Executavel + ':' + sLineBreak + SysErrorMessage(GetLastError));
    Exit;
  end;

  try
    ExitCode := 0;
    if Aguardar and (Info.hProcess <> 0) then
    begin
      WaitForSingleObject(Info.hProcess, INFINITE);
      if GetExitCodeProcess(Info.hProcess, Codigo) then ExitCode := Integer(Codigo);
    end;
  finally
    if Info.hProcess <> 0 then CloseHandle(Info.hProcess);
  end;
end.
