/**
 * Bazde-Game Cloudflare Worker — PlayFab Score & Overall Leaderboard Proxy
 * Endpoint: https://parkour-score-api.usaykk73.workers.dev
 *
 * Gerekli Worker Environment Secrets:
 *   - PLAYFAB_TITLE_ID     (örn. "1A2B3")
 *   - PLAYFAB_SECRET_KEY   (PlayFab Developer Secret Key)
 *
 * Desteklenen uç noktalar:
 *   POST /submit?level=N
 *     Header: X-EntityToken: <PlayFab EntityToken>
 *     Body:   { timeMs, score, overallScore, suns, totalSuns, deaths }
 *     Güncellediği PlayFab istatistikleri:
 *       - Level_NN_Time  (en iyi süre; PlayFab Aggregation: Min veya mevcut ayarına uyumlu)
 *       - Level_NN_Score (bölüm skoru; Aggregation: Max)
 *       - Overall_Score  (tüm bölümlerin toplam skoru; Aggregation: Max)
 *
 *   GET /leaderboard?level=N&mode=time|score|overall&limit=20
 *     Header: X-EntityToken: <PlayFab EntityToken>
 */

const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type, X-EntityToken",
  "Content-Type": "application/json; charset=utf-8",
};

function jsonResponse(data, status = 200) {
  return new Response(JSON.stringify(data), { status, headers: CORS_HEADERS });
}

async function playfabRequest(titleId, path, body, extraHeaders = {}) {
  const url = `https://${titleId}.playfabapi.com${path}`;
  const res = await fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json", ...extraHeaders },
    body: JSON.stringify(body),
  });
  const json = await res.json();
  if (!res.ok || json.code !== 200) {
    throw new Error(json.errorMessage || `PlayFab HTTP ${res.status}`);
  }
  return json.data;
}

async function validateEntityToken(titleId, secretKey, entityToken) {
  if (!entityToken) throw new Error("Missing X-EntityToken");
  const data = await playfabRequest(
    titleId,
    "/Authentication/ValidateEntityToken",
    { EntityToken: entityToken },
    { "X-SecretKey": secretKey }
  );
  const masterId =
    data?.Lineage?.MasterPlayerAccountId || data?.Entity?.Id || null;
  if (!masterId) throw new Error("Could not resolve PlayFabId from EntityToken");
  return {
    playFabId: masterId,
    entityId: data?.Entity?.Id || masterId,
  };
}

function padLevel(level) {
  const n = Math.max(1, Math.min(99, parseInt(level, 10) || 1));
  return String(n).padStart(2, "0");
}

function resolveStatName(mode, level) {
  if (mode === "overall" || parseInt(level, 10) === 0) return "Overall_Score";
  const nn = padLevel(level);
  if (mode === "score") return `Level_${nn}_Score`;
  return `Level_${nn}_Time`;
}

export default {
  async fetch(request, env) {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const titleId = env.PLAYFAB_TITLE_ID;
    const secretKey = env.PLAYFAB_SECRET_KEY;
    if (!titleId || !secretKey) {
      return jsonResponse({ ok: false, error: "Worker PlayFab env vars missing" }, 500);
    }

    const url = new URL(request.url);
    const entityToken = request.headers.get("X-EntityToken");

    try {
      const identity = await validateEntityToken(titleId, secretKey, entityToken);

      // -------------------- POST /submit?level=N --------------------
      if (request.method === "POST" && url.pathname === "/submit") {
        const level = parseInt(url.searchParams.get("level") || "1", 10);
        const body = await request.json();

        const timeMs = Math.round(Number(body.timeMs) || 0);
        const score = Math.round(Number(body.score) || 0);
        const overallScore = Math.round(Number(body.overallScore) || 0);

        const stats = [];
        const nn = padLevel(level);

        if (timeMs > 0 && timeMs < 3600000) {
          stats.push({ StatisticName: `Level_${nn}_Time`, Value: timeMs });
        }
        if (score > 0 && score <= 100000) {
          stats.push({ StatisticName: `Level_${nn}_Score`, Value: score });
        }
        if (overallScore > 0 && overallScore <= 2000000) {
          stats.push({ StatisticName: "Overall_Score", Value: overallScore });
        }

        if (stats.length === 0) {
          return jsonResponse({ ok: false, error: "No valid score/time values" }, 400);
        }

        await playfabRequest(
          titleId,
          "/Server/UpdatePlayerStatistics",
          { PlayFabId: identity.playFabId, Statistics: stats },
          { "X-SecretKey": secretKey }
        );

        return jsonResponse({
          ok: true,
          playFabId: identity.playFabId,
          updated: stats.map((s) => s.StatisticName),
        });
      }

      // -------------------- GET /leaderboard?level=N&mode=time|score|overall --------------------
      if (request.method === "GET" && url.pathname === "/leaderboard") {
        const mode = (url.searchParams.get("mode") || "time").toLowerCase();
        const level = url.searchParams.get("level") || "1";
        const limit = Math.max(1, Math.min(50, parseInt(url.searchParams.get("limit") || "20", 10)));
        const statName = resolveStatName(mode, level);

        const lb = await playfabRequest(
          titleId,
          "/Server/GetLeaderboard",
          {
            StatisticName: statName,
            StartPosition: 0,
            MaxResultsCount: limit,
            ProfileConstraints: { ShowDisplayName: true },
          },
          { "X-SecretKey": secretKey }
        );

        const entries = (lb.Leaderboard || []).map((row) => {
          const displayName =
            row.DisplayName || row.Profile?.DisplayName || "Oyuncu";
          const val = row.StatValue || 0;
          return {
            Rank: (row.Position ?? 0) + 1,
            DisplayName: displayName,
            Entity: { Id: row.PlayFabId, Type: "master_player_account" },
            Scores: [String(val)],
            score: mode === "time" ? 0 : val,
            timeMs: mode === "time" ? val : 0,
            isLocalPlayer: row.PlayFabId === identity.playFabId,
          };
        });

        return jsonResponse({
          ok: true,
          mode,
          statistic: statName,
          Rankings: entries,
        });
      }

      return jsonResponse({ ok: false, error: "Not found" }, 404);
    } catch (err) {
      return jsonResponse({ ok: false, error: String(err.message || err) }, 500);
    }
  },
};
