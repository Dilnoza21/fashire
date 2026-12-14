import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Portfolio and preview images come straight from MinIO / the API; plain <img> keeps them full-size and uncropped.
  reactStrictMode: true,
  // Lets `next dev` and `next build` run side by side without overwriting each other's output.
  distDir: process.env.NEXT_DIST_DIR || ".next",
};

export default nextConfig;
