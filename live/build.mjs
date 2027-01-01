import { apply } from './nebula-live/index.js'
import { readFileSync,writeFileSync } from 'node:fs'
const rows=[]
apply({ on(name,fn){if(name==='webserver/index-inject')fn(rows)} })
if(rows.length!==2 || rows[1].text.includes('</script>'))throw Error('Unexpected injection structure')
const template=readFileSync('preview.template','utf8')
const html=template.replace('/*__CSS__*/',()=>rows[0].text).replace('/*__JS__*/',()=>rows[1].text)
writeFileSync('preview.html',html)
console.log('OK',rows.map(r=>[r.kind,r.text.length]))
