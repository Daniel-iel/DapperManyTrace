"use client";

import { useEffect, useLayoutEffect, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  locales,
  navLabels,
  routeSlugs,
  type Locale,
  type RouteSlug,
} from "@/lib/docs";
import { highlightCode } from "@/lib/highlight";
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
  const html = highlightCode(code);

  async function copyCode() {
    try {
      await navigator.clipboard.writeText(code);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1500);
    } catch {
      // Clipboard access may be unavailable in restricted contexts.
    }
  }

  return (
    <pre className={styles.codePre}>
      <code dangerouslySetInnerHTML={{ __html: html }} />
      <button
        className={styles.copyButton}
        type="button"
        onClick={copyCode}
        aria-label={copied ? "Copied" : "Copy code"}
      >
        {copied ? "Copied" : "Copy"}
      </button>
    </pre>
  );
}

export default function DocsShell({
  locale,
  slug,
  children,
  landing = false,
  tocItems = [],
}: {
  locale: Locale;
  slug: RouteSlug;
  children: React.ReactNode;
  landing?: boolean;
  tocItems?: string[];
}) {
  const [menuOpen, setMenuOpen] = useState(false);
  const [scrollProgress, setScrollProgress] = useState(0);
  const navRef = useRef<HTMLElement>(null);
  const [indicator, setIndicator] = useState({ top: 0, height: 0 });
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
      ? { previous: "Anterior", next: "Proximo", menu: "Navegacao" }
      : locale === "es"
        ? { previous: "Anterior", next: "Siguiente", menu: "Navegacion" }
        : { previous: "Previous", next: "Next", menu: "Navigation" };

  useLayoutEffect(() => {
    const nav = navRef.current;
    if (!nav) return;
    const activeLink = nav.querySelector<HTMLElement>(`.${styles.active}`);
    if (activeLink) {
      setIndicator({
        top: activeLink.offsetTop,
        height: activeLink.offsetHeight,
      });
    }
  }, [slug, locale]);

  useEffect(() => {
    function updateProgress() {
      const html = document.documentElement;
      const scrolled = html.scrollTop;
      const height = html.scrollHeight - html.clientHeight;
      setScrollProgress(height > 0 ? (scrolled / height) * 100 : 0);
    }

    updateProgress();
    document.addEventListener("scroll", updateProgress, { passive: true });
    return () => {
      document.removeEventListener("scroll", updateProgress);
    };
  }, []);

  const navGroups = [
    {
      label: locale === "pt-BR" ? "Comecando" : locale === "es" ? "Comenzando" : "Getting started",
      slugs: ["overview", "installation", "quickstart"] as RouteSlug[],
    },
    {
      label: locale === "pt-BR" ? "Recursos" : locale === "es" ? "Funciones" : "Features",
      slugs: ["configuration", "features", "providers", "dashboard"] as RouteSlug[],
    },
    {
      label: locale === "pt-BR" ? "Projeto" : locale === "es" ? "Proyecto" : "Project",
      slugs: ["api", "architecture"] as RouteSlug[],
    },
  ];

  return (
    <div className={styles.docsShell}>
      <div
        className={styles.progress}
        style={{ width: `${scrollProgress}%` }}
        aria-hidden="true"
      />
      <header className={styles.header}>
        <Link className={styles.brand} href={`/${locale}/`} aria-label="DapperMany.Trace docs">
          <BrandMark />
          <span>DapperMany.Trace</span>
        </Link>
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
            <a href="https://github.com/Daniel-iel/DapperManyTrace" target="_blank" rel="noreferrer" aria-label="GitHub">
              <svg width="18" height="18" viewBox="0 0 16 16" fill="currentColor" aria-hidden="true">
                <path d="M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27.68 0 1.36.09 2 .27 1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8Z" />
              </svg>
            </a>
          </nav>
        </div>
      </header>

      {!landing ? (
        <button
          className={`${styles.navToggle} ${menuOpen ? styles.navToggleOpen : ""}`}
          type="button"
          aria-label={pageLabels.menu}
          aria-expanded={menuOpen}
          aria-controls="docs-navigation"
          onClick={() => setMenuOpen((open) => !open)}
        >
          <svg
            width="20"
            height="20"
            viewBox="0 0 20 20"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.8"
            aria-hidden="true"
          >
            <path d="M2 5h16M2 10h16M2 15h16" />
          </svg>
          <span>{pageLabels.menu}</span>
        </button>
      ) : null}

      <nav
        id="docs-navigation"
        ref={navRef}
        className={`${styles.sidebar} ${menuOpen ? styles.sidebarOpen : ""} ${landing ? styles.sidebarHidden : ""}`}
        aria-label="Documentation"
      >
        <div
          className={styles.sidebarIndicator}
          style={{ top: indicator.top, height: indicator.height }}
        />
        {navGroups.map((group) => (
            <div className={styles.sidebarGroup} key={group.label}>
              <p className={styles.sidebarGroupTitle}>{group.label}</p>
              {group.slugs.map((item) => (
                <Link
                  className={item === slug ? styles.active : undefined}
                  href={`/${locale}/${item}/`}
                  key={item}
                  onClick={() => setMenuOpen(false)}
                >
                  {nav[item]}
                </Link>
              ))}
            </div>
        ))}
        <div className={styles.sidebarFooter}>
          <span>Package</span>
          <code>DapperMany.Trace</code>
        </div>
      </nav>

      {menuOpen ? (
        <button
          className={styles.navBackdrop}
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
      {!landing && tocItems.length > 0 ? (
        <aside className={styles.toc} aria-label="On this page">
          <p className={styles.tocHeading}>
            {locale === "pt-BR" ? "Nesta pagina" : locale === "es" ? "En esta pagina" : "On this page"}
          </p>
          <ul className={styles.tocList}>
            {tocItems.map((title) => {
              const id = title
                .toLowerCase()
                .normalize("NFD")
                .replace(/[\u0300-\u036f]/g, "")
                .replace(/[^a-z0-9]+/g, "-")
                .replace(/^-|-$/g, "");
              return (
                <li key={title}>
                  <a href={`#${id}`}>{title}</a>
                </li>
              );
            })}
          </ul>
        </aside>
      ) : null}
    </div>
  );
}
