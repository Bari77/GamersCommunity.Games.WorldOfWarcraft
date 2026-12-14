import { Environment } from "@core/models/environment.model";

/** Replaces environment.ts in the prod image (Dockerfile, APP_ENV=prod). */
export const environment: Environment = {
    production: true,
    apiUrl: "https://gc-api.bariserv.net/api",
    hubUrl: "https://gc-api.bariserv.net/hubs/lfg?game=worldofwarcraft",
    useMocks: false,
    assetsUrl: "https://gc.bariserv.net/games/worldofwarcraft",
    assetsBaseUrl: "https://host.bariserv.net/GamersCommunity",
};
