"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import {
  ACCENT_COLORS,
  DEFAULT_CONFIG,
  DIMENSION_LIMITS,
  estimatePrice,
  type WardrobeConfig,
  type WardrobeInput,
} from "@/lib/wardrobe";
import { WardrobeScene } from "@/components/WardrobeScene";

type ApiList = { configurations: WardrobeConfig[] };

function getErrorMessage(payload: unknown, fallback: string): string {
  if (
    typeof payload === "object" &&
    payload !== null &&
    "error" in payload &&
    typeof payload.error === "string"
  ) {
    return payload.error;
  }
  return fallback;
}

function asInput(config: WardrobeConfig): WardrobeInput {
  return {
    version: config.version,
    name: config.name,
    width: config.width,
    height: config.height,
    depth: config.depth,
    finish: config.finish,
    accentColor: config.accentColor,
    doorStyle: config.doorStyle,
    mirror: config.mirror,
    interiorLayout: config.interiorLayout,
    drawerCount: config.drawerCount,
    drawerPosition: config.drawerPosition,
  };
}

function formatPrice(value: number): string {
  return new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL",
    maximumFractionDigits: 0,
  }).format(value);
}

export function Configurator() {
  const [config, setConfig] = useState<WardrobeInput>(DEFAULT_CONFIG);
  const [saved, setSaved] = useState<WardrobeConfig[]>([]);
  const [selectedId, setSelectedId] = useState("");
  const [doorsOpen, setDoorsOpen] = useState(false);
  const [frontView, setFrontView] = useState(false);
  const [cameraResetKey, setCameraResetKey] = useState(0);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [messageKind, setMessageKind] = useState<"success" | "error">("success");

  useEffect(() => {
    const controller = new AbortController();
    fetch("/api/configurations", { cache: "no-store", signal: controller.signal })
      .then(async (response) => {
        const payload: unknown = await response.json();
        if (!response.ok) throw new Error(getErrorMessage(payload, "Could not load saved designs."));
        return payload as ApiList;
      })
      .then((payload) => setSaved(payload.configurations))
      .catch((error: unknown) => {
        if (controller.signal.aborted) return;
        setMessage(error instanceof Error ? error.message : "Could not load saved designs.");
        setMessageKind("error");
      });
    return () => controller.abort();
  }, []);

  const update = <Key extends keyof WardrobeInput>(key: Key, value: WardrobeInput[Key]) => {
    setConfig((current) => ({ ...current, [key]: value }));
  };
  const updateDrawerCount = (drawerCount: number) => {
    if (drawerCount === config.drawerCount) return;
    update("drawerCount", drawerCount);
    // Drawer edits are an interior-inspection action: open the doors when
    // needed, and leave them open if the user already opened them.
    if (!doorsOpen) {
      setDoorsOpen(true);
      setFrontView(true);
      setCameraResetKey((current) => current + 1);
    }
  };
  const price = useMemo(() => estimatePrice(config), [config]);

  const toggleDoors = () => {
    const nextOpen = !doorsOpen;
    setDoorsOpen(nextOpen);
    if (nextOpen) {
      setFrontView(true);
      setCameraResetKey((current) => current + 1);
    }
  };

  const save = async () => {
    setBusy(true);
    setMessage("");
    try {
      const response = await fetch("/api/configurations", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(config),
      });
      const payload: unknown = await response.json();
      if (!response.ok) throw new Error(getErrorMessage(payload, "Could not save this design."));
      const created = (payload as { configuration: WardrobeConfig }).configuration;
      setSaved((current) => [created, ...current]);
      setSelectedId(created.id);
      setMessage("Design saved to your studio.");
      setMessageKind("success");
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Could not save this design.");
      setMessageKind("error");
    } finally {
      setBusy(false);
    }
  };

  const load = () => {
    const selected = saved.find((item) => item.id === selectedId);
    if (!selected) return;
    setConfig(asInput(selected));
    setDoorsOpen(false);
    setMessage(`“${selected.name}” is ready to edit.`);
    setMessageKind("success");
  };

  const remove = async () => {
    if (!selectedId) return;
    setBusy(true);
    setMessage("");
    try {
      const response = await fetch(`/api/configurations?id=${encodeURIComponent(selectedId)}`, {
        method: "DELETE",
      });
      const payload: unknown = await response.json();
      if (!response.ok) throw new Error(getErrorMessage(payload, "Could not delete this design."));
      setSaved((current) => current.filter((item) => item.id !== selectedId));
      setSelectedId("");
      setMessage("Saved design removed.");
      setMessageKind("success");
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Could not delete this design.");
      setMessageKind("error");
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className="studio">
      <header className="topbar">
        <Link className="brand" href="/" aria-label="Formify home">
          <span className="brand-mark">f.</span>
          <span>formify<span className="brand-separator"> / </span><span className="brand-light">wardrobe studio</span></span>
        </Link>
        <div className="topbar-right">
          <span className="studio-status"><i /> Design studio</span>
          <span className="edition">OBJECT 01 <b>·</b> MADE TO MEASURE</span>
        </div>
      </header>

      <section className="workspace">
        <div className="preview-column">
          <div className="preview-heading">
            <div>
              <p className="eyebrow">YOUR SPACE, REIMAGINED</p>
              <h1>A place for <em>everything.</em></h1>
              <p className="preview-subtitle">A considered wardrobe, made around you.</p>
            </div>
            <div className="dimensions-badge">
              <span>W</span> {config.width} <b>×</b> <span>H</span> {config.height} <b>×</b> <span>D</span> {config.depth}
              <small>CM</small>
            </div>
          </div>
          <div className="canvas-card">
            <WardrobeScene
              config={config}
              doorsOpen={doorsOpen}
              frontView={frontView}
              resetKey={cameraResetKey}
            />
            <div className="canvas-note"><span className="drag-icon">↗</span> DRAG TO EXPLORE</div>
            <div className="canvas-index"><span>01</span> / 01</div>
            <div className="material-chip"><span className={`finish-dot finish-${config.finish}`} /> {config.finish === "oak" ? "OAK" : config.finish === "walnut" ? "WALNUT" : "PAINT"}</div>
            <div className="canvas-tools" aria-label="Preview camera controls">
              <button
                type="button"
                onClick={() => setFrontView((current) => !current)}
                aria-pressed={frontView}
              >
                {frontView ? "ORBIT VIEW" : "FRONT VIEW"}
              </button>
              <button
                type="button"
                onClick={() => {
                  setFrontView(false);
                  setCameraResetKey((current) => current + 1);
                }}
                aria-label="Reset camera"
                title="Reset camera"
              >
                ↺
              </button>
            </div>
          </div>
          <div className="preview-footer">
            <div><span className="footer-number">01</span><span>Designed for real living</span></div>
            <span className="preview-caption">Every detail, in its right place.</span>
          </div>
        </div>

        <aside className="config-panel">
          <div className="panel-title-row">
            <div>
              <p className="eyebrow">CONFIGURE</p>
              <h2>Your wardrobe</h2>
            </div>
            <span className="step-count">01 <span>/ 03</span></span>
          </div>

          <div className="config-scroll">
            <section className="control-section">
              <div className="section-heading"><span className="section-number">01</span><h3>Dimensions</h3><span className="section-unit">CM</span></div>
              {(Object.keys(DIMENSION_LIMITS) as Array<keyof typeof DIMENSION_LIMITS>).map((key) => {
                const limit = DIMENSION_LIMITS[key];
                return (
                  <label className="range-control" key={key}>
                    <span className="range-label">{limit.label}<strong>{config[key]} <small>cm</small></strong></span>
                    <input
                      type="range"
                      min={limit.min}
                      max={limit.max}
                      step={limit.step}
                      value={config[key]}
                      onChange={(event) => update(key, Number(event.target.value))}
                      aria-label={`${limit.label}, ${config[key]} centimeters`}
                    />
                    <span className="range-ends"><span>{limit.min}</span><span>{limit.max}</span></span>
                  </label>
                );
              })}
            </section>

            <section className="control-section">
              <div className="section-heading"><span className="section-number">02</span><h3>Finish</h3></div>
              <div className="choice-row" role="group" aria-label="Wardrobe finish">
                {(["oak", "walnut"] as const).map((finish) => (
                  <button
                    className={`finish-option ${config.finish === finish ? "is-selected" : ""}`}
                    key={finish}
                    type="button"
                    onClick={() => update("finish", finish)}
                    aria-pressed={config.finish === finish}
                  >
                    <span className={`finish-swatch finish-${finish}`} />
                    <span>{finish === "oak" ? "Oak" : "Walnut"}</span>
                  </button>
                ))}
              </div>
            </section>

            <section className="control-section">
              <div className="section-heading"><span className="section-number">03</span><h3>Door Color</h3></div>
              <div className="choice-row" role="group" aria-label="Door color finish">
                <button
                  className={`finish-option ${config.finish === "painted" ? "is-selected" : ""}`}
                  type="button"
                  onClick={() => update("finish", "painted")}
                  aria-pressed={config.finish === "painted"}
                >
                  <span className="finish-swatch finish-painted" />
                  <span>Paint</span>
                </button>
              </div>
              <div className="color-row">
                <span className="color-label">Color</span>
                <div className="swatches" role="group" aria-label="Door color">
                  {ACCENT_COLORS.map((color) => (
                    <button
                      type="button"
                      key={color.value}
                      className={`color-swatch ${config.accentColor === color.value ? "is-selected" : ""}`}
                      style={{ backgroundColor: color.value }}
                      onClick={() => update("accentColor", color.value)}
                      aria-label={color.name}
                      aria-pressed={config.accentColor === color.value}
                    />
                  ))}
                </div>
              </div>
            </section>

            <section className="control-section">
              <div className="section-heading"><span className="section-number">04</span><h3>Doors</h3></div>
              <div className="segmented-control" role="group" aria-label="Door style">
                <button type="button" className={config.doorStyle === "hinged" ? "active" : ""} onClick={() => update("doorStyle", "hinged")} aria-pressed={config.doorStyle === "hinged"}>Hinged</button>
                <button type="button" className={config.doorStyle === "sliding" ? "active" : ""} onClick={() => update("doorStyle", "sliding")} aria-pressed={config.doorStyle === "sliding"}>Sliding</button>
              </div>
              <button className={`preview-toggle ${doorsOpen ? "is-open" : ""}`} type="button" onClick={toggleDoors}>
                <span className="toggle-symbol">{doorsOpen ? "−" : "+"}</span>
                {doorsOpen ? "Close doors" : "Open doors fully"}
                <span className="toggle-arrow">↗</span>
              </button>
            </section>

            <section className="control-section">
              <div className="section-heading"><span className="section-number">05</span><h3>Mirror</h3></div>
              <div className="select-line">
                <label htmlFor="mirror-select">Mirror placement</label>
                <select id="mirror-select" value={config.mirror} onChange={(event) => update("mirror", event.target.value as WardrobeInput["mirror"])}>
                  <option value="none">None</option>
                  <option value="full">Both doors</option>
                  <option value="left">Left door</option>
                  <option value="right">Right door</option>
                </select>
              </div>
            </section>

            <section className="control-section">
              <div className="section-heading"><span className="section-number">06</span><h3>Interior</h3></div>
              <div className="select-line">
                <label htmlFor="layout-select">Interior layout</label>
                <select id="layout-select" value={config.interiorLayout} onChange={(event) => update("interiorLayout", event.target.value as WardrobeInput["interiorLayout"])}>
                  <option value="hanging">Hanging</option>
                  <option value="mixed">Mixed</option>
                  <option value="shelves">Shelves</option>
                </select>
              </div>
              <div className="drawer-row">
                <label htmlFor="drawer-count">Drawers: {config.drawerCount}</label>
                <div className="stepper">
                  <button type="button" aria-label="Remove a drawer" onClick={() => updateDrawerCount(Math.max(0, config.drawerCount - 1))}>−</button>
                  <output id="drawer-count" aria-label="Drawer count">{config.drawerCount}</output>
                  <button type="button" aria-label="Add a drawer" onClick={() => updateDrawerCount(Math.min(4, config.drawerCount + 1))}>+</button>
                </div>
              </div>
              {config.drawerCount > 0 && (
                <div className="select-line drawer-position">
                  <label htmlFor="drawer-position">Drawer position</label>
                  <select id="drawer-position" value={config.drawerPosition} onChange={(event) => update("drawerPosition", event.target.value as WardrobeInput["drawerPosition"])}>
                    <option value="bottom">Bottom</option>
                    <option value="middle">Middle</option>
                  </select>
                </div>
              )}
            </section>

            <section className="control-section save-section">
              <div className="section-heading"><span className="section-number">07</span><h3>Save your design</h3></div>
              <label className="name-field" htmlFor="design-name">Give it a name</label>
              <input className="text-input" id="design-name" maxLength={48} value={config.name} onChange={(event) => update("name", event.target.value)} />
              <div className="saved-select-row">
                <select aria-label="Saved designs" value={selectedId} onChange={(event) => setSelectedId(event.target.value)}>
                  <option value="">Your saved designs ({saved.length})</option>
                  {saved.map((item) => <option value={item.id} key={item.id}>{item.name}</option>)}
                </select>
                <button type="button" className="text-button" onClick={load} disabled={!selectedId}>Load</button>
                <button type="button" className="text-button delete-button" onClick={remove} disabled={!selectedId || busy}>Delete</button>
              </div>
              {message && <p className={`status-message ${messageKind}`} role="status">{message}</p>}
            </section>
          </div>

          <div className="panel-bottom">
            <div className="estimate"><span>ESTIMATED STARTING PRICE</span><strong>{formatPrice(price)}</strong></div>
            <button type="button" className="save-button" onClick={save} disabled={busy || !config.name.trim()}>
              {busy ? "Saving…" : "Save configuration"} <span>↗</span>
            </button>
            <p className="estimate-note">A first look at your investment · final quote to follow</p>
          </div>
        </aside>
      </section>
      <footer className="page-footer"><span>FORMIFY STUDIO © 2025</span><span>Thoughtfully made. Made for you.</span><span>CRAFTED TO FIT <b>✳</b></span></footer>
    </main>
  );
}
