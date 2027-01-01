import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "export",
  trailingSlash: true,
  basePath: process.env.NODE_ENV === "development" ? undefined : "/DataTrace",
  images: {
    unoptimized: true,
  },
};

export default nextConfig;
