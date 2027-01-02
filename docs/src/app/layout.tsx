import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "DapperMany.Trace - .NET Query Observability",
  description:
    "Monitore queries Dapper com runtime, analyzer Roslyn, source generator e dashboard.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
