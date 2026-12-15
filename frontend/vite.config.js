import { defineConfig, loadEnv } from 'vite'

export default defineConfig(({ mode, command }) => {
  const env = loadEnv(mode, process.cwd(), ['DEV_', 'VITE_'])
  const required = ['VITE_DEMO_API_PATH', 'VITE_OUTLOOK_PATH']
  if (command === 'serve') required.push('DEV_API_PROXY_PATH', 'DEV_BACKEND_URL')
  for (const name of required) {
    if (!env[name]) throw new Error('Configura ' + name + ' en el entorno de Vite.')
  }

  return {
    base: './',
    cacheDir: '.vite-cache',
    server: { proxy: env.DEV_BACKEND_URL && env.DEV_API_PROXY_PATH
      ? { [env.DEV_API_PROXY_PATH]: { target: env.DEV_BACKEND_URL, ws: true } }
      : undefined },
  }
})
