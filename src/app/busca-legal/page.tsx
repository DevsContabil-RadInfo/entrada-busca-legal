import { ValidacaoFiscal } from "@/components/ValidacaoFiscal";

/** Rota aberta pelo host Delphi (CRotaNota = '/busca-legal/?codloja=X&numeronota=Y'). */
export default function Page() {
  return <ValidacaoFiscal />;
}
