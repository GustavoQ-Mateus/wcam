import { translate, type Language, type MessageKey } from "./i18n";

export interface DipView {
  summary: string;
  stage: string | null;
  file: string | null;
}

const MAX_FRACTION_DIGITS = 1;
const STAGES = ["decode", "transfer", "color", "deliver"] as const;
const CAUSE_KEYS: Readonly<Record<string, MessageKey>> = {
  phone: "dev.dip_cause_phone",
  network: "dev.dip_cause_network",
  agent_loop: "dev.dip_cause_agent_loop",
  decode: "dev.dip_cause_decode",
  transfer: "dev.dip_cause_transfer",
  color: "dev.dip_cause_color",
  deliver: "dev.dip_cause_deliver",
};

export function dipView(language: Language, data: Readonly<Record<string, unknown>>): DipView {
  const cause = typeof data.cause === "string" ? data.cause : "";
  const summary = translate(language, "dev.dip_summary", {
    duration: formatNumber(language, data.durationMs),
    fps: formatNumber(language, data.minFps),
    cause: causeLabel(language, cause),
  });
  return { summary, stage: worstStage(language, data.stages), file: fileName(data.file) };
}

function causeLabel(language: Language, cause: string): string {
  return translate(language, CAUSE_KEYS[cause] ?? "dev.dip_cause_unknown");
}

function worstStage(language: Language, stages: unknown): string | null {
  if (typeof stages !== "object" || stages === null) return null;
  const values = stages as Record<string, unknown>;
  let worst: { stage: string; milliseconds: number } | null = null;
  for (const stage of STAGES) {
    const milliseconds = values[stage];
    if (typeof milliseconds !== "number") continue;
    if (worst === null || milliseconds > worst.milliseconds) worst = { stage, milliseconds };
  }
  if (worst === null) return null;
  return `${causeLabel(language, worst.stage)} ${formatNumber(language, worst.milliseconds)} ms`;
}

function fileName(file: unknown): string | null {
  if (typeof file !== "string" || file === "") return null;
  return file.split(/[\\/]/).pop() ?? file;
}

function formatNumber(language: Language, value: unknown): string {
  if (typeof value !== "number" || !Number.isFinite(value)) return "?";
  return new Intl.NumberFormat(language, { maximumFractionDigits: MAX_FRACTION_DIGITS }).format(value);
}
