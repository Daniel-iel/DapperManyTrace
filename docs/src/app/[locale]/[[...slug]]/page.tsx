import {
  getDocPage,
  isLocale,
  locales,
  routeSlugs,
  type RouteSlug,
} from "@/lib/docs";
import { notFound } from "next/navigation";
import Link from "next/link";
import DocsShell, { CodeBlock } from "../DocsShell";
import styles from "../docs.module.css";

export function generateStaticParams() {
  return locales.flatMap((locale) =>
    [
      { locale, slug: [] },
      ...routeSlugs.map((slug) => ({ locale, slug: [slug] })),
    ],
  );
}

export default async function DocsPage({
  params,
}: {
  params: Promise<{ locale: string; slug?: string[] }>;
}) {
  const { locale, slug } = await params;
  if (!isLocale(locale)) {
    notFound();
  }

  const route = (slug?.[0] ?? "overview") as RouteSlug;
  if (!routeSlugs.includes(route)) {
    notFound();
  }

  if (!slug?.length) {
    const pt = locale === "pt-BR";
    const es = locale === "es";
    return (
      <DocsShell locale={locale} slug={route} landing>
        <div className={styles.heroLanding}>
          <svg className={styles.heroChevrons} viewBox="0 0 520 300" aria-hidden="true">
            <polyline className={`${styles.chev} ${styles.chev1}`} points="40,40 130,150 40,260" />
            <polyline className={`${styles.chev} ${styles.chev2}`} points="150,40 240,150 150,260" />
            <polyline className={`${styles.chev} ${styles.chev3}`} points="250,40 340,150 250,260" />
            <polyline className={`${styles.chev} ${styles.chev4}`} points="350,40 440,150 350,260" />
            <polyline className={`${styles.chev} ${styles.chev5}`} points="440,40 500,150 440,260" />
          </svg>
          <p className={styles.heroEyebrow}>
            {pt ? "Observabilidade de queries Dapper em .NET" : es ? "Observabilidad de queries Dapper en .NET" : "Dapper query observability for .NET"}
          </p>
          <h1>
            {pt ? "Veja o que cada query está fazendo." : es ? "Descubre que hace cada consulta." : "Know what every query is doing."}
          </h1>
          <p className={styles.heroDescription}>
            {pt
              ? "DapperMany.Trace mede duração, SQL, parâmetros, sucesso e falhas, exporta relatórios e fornece integração com sink sem executar planos de consulta."
              : es
                ? "DapperMany.Trace mide duración, SQL, parámetros, éxito y fallos, exporta informes y ofrece integración con sinks sin ejecutar planes de consulta."
                : "DapperMany.Trace captures duration, SQL, parameters, success and failures, exports reports and integrates with sinks without execution-plan privileges."}
          </p>
          <div className={styles.heroActions}>
            <Link className={styles.heroPrimary} href={`/${locale}/quickstart/`}>
              {pt ? "Ver início rápido" : es ? "Ver inicio rápido" : "See quickstart"}
            </Link>
            <Link className={styles.heroSecondary} href={`/${locale}/installation/`}>
              {pt ? "Instalação" : es ? "Instalación" : "Installation"}
            </Link>
          </div>
          <CodeBlock code={`var customer = await QueryMonitor.TrackAsync(
    connection,
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    "QueryFirstOrDefaultAsync",
    () => connection.QueryFirstOrDefaultAsync<Customer>(
        "SELECT Id, Name FROM Customers WHERE Id = @Id",
        new { Id = id }),
    new { Id = id });`} />
          <div className={styles.heroStats}>
            <div><strong>4</strong><span>{pt ? "bancos suportados" : es ? "bases soportadas" : "supported databases"}</span></div>
            <div><strong>0</strong><span>{pt ? "instrumentação manual" : es ? "instrumentación manual" : "manual instrumentation"}</span></div>
            <div><strong>1</strong><span>{pt ? "chamada para capturar" : es ? "llamada para capturar" : "call to capture"}</span></div>
          </div>
        </div>
      </DocsShell>
    );
  }

  const page = getDocPage(locale, route);

  return (
    <DocsShell
      locale={locale}
      slug={route}
      tocItems={page.sections.map((section) => section.title)}
    >
      <article>
        <header className={styles.articleHeader}>
          <span className={styles.eyebrow}>{page.eyebrow}</span>
          <h1>{page.title}</h1>
          <p>{page.description}</p>
        </header>
        {page.sections.map((section) => {
          const id = section.title
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/[^a-z0-9]+/g, "-")
            .replace(/^-|-$/g, "");
          return (
          <section className={styles.section} id={id} key={section.title}>
            <h2>{section.title}</h2>
            {section.paragraphs.map((paragraph) => (
              <p key={paragraph}>{paragraph}</p>
            ))}
            {section.code ? (
              <CodeBlock code={section.code} />
            ) : null}
          </section>
          );
        })}
      </article>
    </DocsShell>
  );
}
