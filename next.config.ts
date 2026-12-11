import type { NextConfig } from "next";

/** Pacote estatico servido pelo host Delphi em https://buscalegal.app/ (WebView2). */
const nextConfig: NextConfig = {
  output: "export",
  trailingSlash: true,
  images: { unoptimized: true },
};

export default nextConfig;
