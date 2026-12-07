import { describe, expect, it } from "vitest";
import { dipView } from "./dip-event";

function dip(overrides: Record<string, unknown> = {}): Record<string, unknown> {
  return {
    startedAt: "2026-12-07T18:00:00Z",
    durationMs: 412,
    worstGapMs: 180.4,
    minFps: 21.6,
    cause: "decode",
    stages: { decode: 41.25, transfer: 2, color: 6, deliver: 1 },
    file: "C:\\Users\\x\\AppData\\Local\\wcam\\logs\\dev\\dips-20261207T180000Z.csv",
    ...overrides,
  };
}

describe("dip event", () => {
  it("summary shows duration, lowest fps and translated cause", () => {
    const view = dipView("pt-BR", dip());

    expect(view.summary).toBe("412 ms, mínimo 21,6 fps, causa: decodificação");
  });

  it("unknown cause falls back to the unknown text", () => {
    const view = dipView("en", dip({ cause: "cosmic_rays" }));

    expect(view.summary).toBe("412 ms, lowest 21.6 fps, cause: unknown");
  });

  it("agent loop cause uses its own text", () => {
    const view = dipView("en", dip({ cause: "agent_loop" }));

    expect(view.summary).toContain("cause: agent busy");
  });

  it("stage shows the slowest stage with its time", () => {
    const view = dipView("en", dip());

    expect(view.stage).toBe("decoding 41.3 ms");
  });

  it("stage time uses the portuguese decimal separator", () => {
    const view = dipView("pt-BR", dip());

    expect(view.stage).toBe("decodificação 41,3 ms");
  });

  it("missing stages give no stage", () => {
    const view = dipView("en", dip({ stages: null }));

    expect(view.stage).toBeNull();
  });

  it("file shows only the file name", () => {
    const view = dipView("en", dip());

    expect(view.file).toBe("dips-20261207T180000Z.csv");
  });

  it("missing numbers show a question mark", () => {
    const view = dipView("en", dip({ durationMs: undefined, minFps: "x" }));

    expect(view.summary).toBe("? ms, lowest ? fps, cause: decoding");
  });
});
