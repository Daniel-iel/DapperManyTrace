"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  locales,
  navLabels,
  routeSlugs,
  type Locale,
  type RouteSlug,
} from "@/lib/docs";
import styles from "./docs.module.css";

function BrandMark() {
  return (
    <svg className={styles.brandMark} viewBox="0 0 72 72" aria-hidden="true">
      <path d="M20 20L46 46M20 20L20 46M20 46L46 20M46 20L58 32M46 46L58 58" />
      <circle cx="20" cy="20" r="7" />
      <circle cx="46" cy="46" r="7" className={styles.markSolid} />
      <circle cx="58" cy="58" r="7" />
      <circle cx="46" cy="20" r="7" className={styles.markSolid} />
    </svg>
  );
}

export function CodeBlock({ code }: { code: string }) {
  const [copied, setCopied] = useState(false);

  async function copyCode() {
    await navigator.clipboard.writeText(code);
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1600);
  }

  return (
    <div className={styles.codeBlock}>
      <button
        className={styles.copyButton}
        type="button"
        onClick={copyCode}
        aria-label="Copy code"
      >
        {copied ? "Copied" : "Copy"}
      </button>
      <pre>
        <code>{code}</code>
      </pre>
    </div>
  );
}

export default function DocsShell({
  locale,
  slug,
  children,
  landing = false,
}: {
  locale: Locale;
  slug: RouteSlug;
  children: React.ReactNode;
  landing?: boolean;
}) {
  const [menuOpen, setMenuOpen] = useState(false);
  const router = useRouter();
  const nav = navLabels[locale];
  const currentIndex = routeSlugs.indexOf(slug);
  const previous = currentIndex > 0 ? routeSlugs[currentIndex - 1] : null;
  const next =
    currentIndex < routeSlugs.length - 1
      ? routeSlugs[currentIndex + 1]
      : null;
  const pageLabels =
    locale === "pt-BR"
      ? { previous: "Anterior", next: "Proximo", menu: "Menu" }
      : locale === "es"
        ? { previous: "Anterior", next: "Siguiente", menu: "Menu" }
        : { previous: "Previous", next: "Next", menu: "Menu" };

  return (
    <div className={styles.docsShell}>
      <header className={styles.header}>
        <Link className={styles.brand} href={`/${locale}/`} aria-label="DapperMany.Trace docs">
          <BrandMark />
          <span>DapperMany.Trace</span>
        </Link>
        <button
          className={styles.mobileMenu}
          type="button"
          aria-expanded={menuOpen}
          aria-controls="docs-navigation"
          onClick={() => setMenuOpen((open) => !open)}
        >
          {pageLabels.menu}
        </button>
        <div className={styles.topActions}>
          <div className={styles.langSwitch} aria-label="Documentation language">
            {locales.map((item) => (
              <button
                type="button"
                className={item === locale ? styles.langActive : styles.langBtn}
                key={item}
                onClick={() => router.push(`/${item}/${slug}/`)}
              >
                {item === "pt-BR" ? "PT" : item.toUpperCase()}
              </button>
            ))}
          </div>
          <span className={styles.versionBadge}>
            {locale === "pt-BR" ? "v1.0 · pré-lançamento" : locale === "es" ? "v1.0 · prelanzamiento" : "v1.0 · pre-release"}
          </span>
          <Link className={styles.installLink} href={`/${locale}/installation/`}>
            {locale === "pt-BR" ? "Instalação" : locale === "es" ? "Instalación" : "Installation"}
          </Link>
          <nav className={styles.topLinks} aria-label="External navigation">
            <a href="https://github.com/Daniel-iel/DataTrace" target="_blank" rel="noreferrer" aria-label="GitHub">
              <svg width="18" height="18" viewBox="0 0 16 16" fill="currentColor" aria-hidden="true">
                <path d="M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27.68 0 1.36.09 2 .27 1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8Z" />
              </svg>
            </a>
          </nav>
        </div>
      </header>

      <aside
        id="docs-navigation"
        className={`${styles.sidebar} ${menuOpen ? styles.sidebarOpen : ""} ${landing ? styles.sidebarHidden : ""}`}
      >
        <nav aria-label="Documentation">
          <p>Documentation</p>
          {routeSlugs.map((item) => (
            <Link
              className={item === slug ? styles.active : undefined}
              href={`/${locale}/${item}/`}
              key={item}
              onClick={() => setMenuOpen(false)}
            >
              {nav[item]}
            </Link>
          ))}
        </nav>
        <div className={styles.sidebarFooter}>
          <span>Package</span>
          <code>DapperMany.Trace</code>
        </div>
      </aside>

      {menuOpen ? (
        <button
          className={styles.backdrop}
          type="button"
          aria-label="Close navigation"
          onClick={() => setMenuOpen(false)}
        />
      ) : null}

      <main className={`${styles.content} ${landing ? styles.landingContent : ""}`}>
        {children}
        {!landing ? <nav className={styles.pageNav} aria-label="Page navigation">
          {previous ? (
            <Link href={`/${locale}/${previous}/`}>
              <span>{pageLabels.previous}</span>
              <strong>{nav[previous]}</strong>
            </Link>
          ) : (
            <span />
          )}
          {next ? (
            <Link className={styles.nextPage} href={`/${locale}/${next}/`}>
              <span>{pageLabels.next}</span>
              <strong>{nav[next]}</strong>
            </Link>
          ) : null}
        </nav> : null}
      </main>
    </div>
  );
}
