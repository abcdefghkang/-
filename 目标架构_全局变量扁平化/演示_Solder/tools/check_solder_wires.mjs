// 用 Solder 官方类型解析检查 .ovi 里所有断线（红叉）及其原因。
// 运行：从 C:/temp/solder 目录执行：node <此脚本路径> <工程目录绝对路径>
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const SOLDER = 'C:/temp/solder';
const projDir = (process.argv[2] || 'C:/Users/heiyashi/Desktop/新建文件夹 (5)/新建工程/Solder工程').replace(/\\/g, '/');
const { leer } = await import(pathToFileURL(SOLDER + '/core/model/qvi-format.mjs').href);
const Gr = await import(pathToFileURL(SOLDER + '/core/model/graph.mjs').href);
const { buildHierarchy } = await import(pathToFileURL(SOLDER + '/editor/src/window/hierarchy-client.mjs').href);

const cat0 = Gr.cargarCatalogo(
  JSON.parse(readFileSync(SOLDER + '/docs/schema/blocks.json', 'utf8')),
  JSON.parse(readFileSync(SOLDER + '/docs/schema/properties.json', 'utf8')),
);
const rootFile = projDir + '初始配置读取.ovi';
const gFile = projDir + '全局变量.ovi';
const texts = { [gFile]: readFileSync(gFile, 'utf8') };
// 加载子VI/ 目录下所有占位子 VI（config.vi = 子VI/xxx.ovi）
const subDir = projDir + '子VI/';
if (existsSync(subDir)) {
  for (const f of readdirSync(subDir).filter((f) => f.endsWith('.ovi'))) {
    texts[subDir + f] = readFileSync(subDir + f, 'utf8');
  }
}
const h = buildHierarchy({ rootKey: rootFile, rootText: readFileSync(rootFile, 'utf8'), texts, baseCatalog: cat0, readOVI: leer, oviLibRoot: projDir });
const g = h.graph, cat = h.catalog;
const byId = new Map(g.nodos.map((n) => [n.id, n]));
const nm = (id) => { const n = byId.get(id); return n ? (n.name || n.tipo) : id; };
const t = Gr.tipos(g, cat);
let bad = 0;
for (const c of g.cables) {
  const info = t.cables.get(c.id);
  if (info?.roto) {
    bad++;
    console.log('ROTO:', `${nm(c.de.nodo)}.${c.de.puerto} -> ${nm(c.a.nodo)}.${c.a.puerto}`);
    console.log('     ', info.roto);
  }
}
console.log(`=== BROKEN ${bad} of ${g.cables.length} ===`);
console.log(`HIERARCHY ERRORS ${h.errors.length}`, JSON.stringify(h.errors));
