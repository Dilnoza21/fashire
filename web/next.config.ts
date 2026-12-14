import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Portfolio and preview images come straight from MinIO / the API; plain <img> keeps them full-size and uncropped.
  reactStrictMode: true,
};

export default nextConfig;
