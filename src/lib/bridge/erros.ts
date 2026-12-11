export class BridgeError extends Error {
  readonly code: string;
  readonly detalhes?: string[];
  constructor(aErro: { code: string; message: string; detalhes?: string[] }) {
    super(aErro.message);
    this.name = "BridgeError";
    this.code = aErro.code;
    this.detalhes = aErro.detalhes;
  }
}
