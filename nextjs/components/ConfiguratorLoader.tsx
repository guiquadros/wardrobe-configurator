"use client";

import dynamic from "next/dynamic";

const Configurator = dynamic(
  () => import("@/components/Configurator").then((module) => module.Configurator),
  {
    ssr: false,
    loading: () => (
      <main className="loading-screen">
        <span className="loading-mark">F</span>
        <p>Preparing your studio…</p>
      </main>
    ),
  },
);

export function ConfiguratorLoader() {
  return <Configurator />;
}
