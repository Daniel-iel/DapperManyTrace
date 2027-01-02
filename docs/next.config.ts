import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "export",
  trailingSlash: true,
  basePath: process.env.NODE_ENV === "development" ? undefined : "/DapperManyTrace",
  images: {
    unoptimized: true,
  },
};

export default nextConfig;
