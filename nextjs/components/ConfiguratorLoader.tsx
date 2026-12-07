"use client";

import dynamic from "next/dynamic";
import { FormifyMark } from "@/components/FormifyLogo";

const Configurator = dynamic(
  () => import("@/components/Configurator").then((module) => module.Configurator),
  {
    ssr: false,
    loading: () => (
      <main className="loading-screen">
        <FormifyMark className="loading-mark" />
        <p>Preparing your studio…</p>
      </main>
    ),
  },
);

export function ConfiguratorLoader() {
  return <Configurator />;
}
