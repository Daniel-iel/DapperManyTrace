import type { Metadata } from "next";
import { isLocale, locales } from "@/lib/docs";

export function generateStaticParams() {
  return locales.map((locale) => ({ locale }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ locale: string }>;
}): Promise<Metadata> {
  const { locale } = await params;
  const validLocale = isLocale(locale) ? locale : "en";
  const languages = {
    "pt-BR": "pt-BR",
    en: "en",
    es: "es",
  };

  return {
    title: {
      default: "DapperMany.Trace Documentation",
      template: "%s | DapperMany.Trace",
    },
    description:
      validLocale === "pt-BR"
        ? "Documentacao completa do DapperMany.Trace para .NET e Dapper."
        : validLocale === "es"
          ? "Documentacion completa de DapperMany.Trace para .NET y Dapper."
          : "Complete DapperMany.Trace documentation for .NET and Dapper.",
    alternates: {
      languages,
    },
  };
}

export default async function LocaleLayout({
  children,
  params,
}: {
  children: React.ReactNode;
  params: Promise<{ locale: string }>;
}) {
  const { locale } = await params;

  return (
    <div lang={isLocale(locale) ? locale : "en"}>
      {children}
    </div>
  );
}
