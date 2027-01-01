import { readFileSync } from 'node:fs'

export const name = 'nebula-live'

function load(path, encoding = 'utf8') {
  return readFileSync(new URL('./' + path, import.meta.url), encoding)
}
export function apply(ctx) {
  ctx.on('webserver/index-inject', table => {
    try {
      const data = JSON.parse(load('timing.json'))
      for (const key of ['seal', 'type', 'halo']) {
        data[key] = 'data:image/png;base64,' + load(key + '.png', 'base64')
      }
      data.video = 'data:video/webm;base64,' + load('intro.webm', 'base64')
      const text = '(' + load('stage.js') + ')(' + JSON.stringify(data) + ');'
      table.push({ kind: 'style', text: load('stage.css') },
                 { kind: 'script', placement: 'body', text })
    } catch (error) {
      console.warn('[nebula-live] Artwork unavailable. Using standard window.', error.message)
    }
  })
}
