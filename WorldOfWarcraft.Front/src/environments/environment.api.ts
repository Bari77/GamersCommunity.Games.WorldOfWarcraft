import { Environment } from "@core/models/environment.model";

export const environment: Environment = {
    production: false,
    apiUrl: "http://localhost:8081/api",
    hubUrl: "http://localhost:8081/hubs/lfg?game=worldofwarcraft",
    useMocks: false,
    assetsUrl: "http://localhost:4201",
    assetsBaseUrl: "https://host.bariserv.net/GamersCommunity",
};
