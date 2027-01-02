"use client";

import { useEffect } from "react";

export default function Home() {
  useEffect(() => {
    const base = window.location.pathname.startsWith("/DapperManyTrace")
      ? "/DapperManyTrace"
      : "";
    window.location.replace(`${base}/pt-BR/`);
  }, []);

  return (
    <main>
      <p>Redirecionando para a documentacao...</p>
    </main>
  );
}
