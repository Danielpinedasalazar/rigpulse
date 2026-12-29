// Vite runs this configuration during development and builds.
// The plugins process React components and generate CSS from Tailwind utilities used by the
// app.
import tailwindcss from '@tailwindcss/vite'   // Generate the stylesheet from utility classes.
import react from '@vitejs/plugin-react'      // Process React components.
import { defineConfig } from 'vite'           // Typed development and build configuration.

// ------------------------------------------------------------
// STEP 1: Enable the React and Tailwind plugins.
// ------------------------------------------------------------

// defineConfig supplies editor type information.
// The default export is the configuration Vite loads.
export default defineConfig({
  plugins: [react(), tailwindcss()],

  // ------------------------------------------------------------
  // STEP 2: Forward development requests to the API.
  // ------------------------------------------------------------

  // These proxy rules apply to the development server.
  // In the deployed web image, nginx/default.conf.template handles the corresponding paths.
  server: {
    proxy: {
      // Forward HTTP calls such as /api/equipment to the local ASP.NET server, preserving the
      // path.
      '/api': 'http://localhost:8080',
      // SignalR negotiates a transport over HTTP. ws permits the WebSocket upgrade on this path
      // for two-way communication over a persistent connection.
      '/hubs': { target: 'http://localhost:8080', ws: true },
    }
  }
})
