// Package only freshly rendered CI output. Requires GNU tar on the Linux runner.
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { readFileSync, readdirSync, mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

const [input, destination, revision] = process.argv.slice(2);
assert.match(revision, /^(?:[a-f0-9]{40}|[a-f0-9]{64})$/);
const root = resolve(input);
const out = resolve(destination);
const restored = join(out, 'restored');
const hash = path => createHash('sha256').update(readFileSync(path)).digest('hex');
function inventory(dir) {
  const files = [];
  function visit(relative) {
    for (const entry of readdirSync(join(dir,relative), {withFileTypes:true})) {
      const name = join(relative,entry.name);
      if (entry.isDirectory()) visit(name);
      else {
        assert(entry.isFile(), 'Unexpected link or special file');
        files.push([name,hash(join(dir,name))]);
      }
    }
  }
  visit('');
  return Object.fromEntries(files.sort(([a],[b])=>a<b?-1:a>b?1:0));
}
const files = inventory(root);
assert(files['index.html'] && files['sw.js'] && files['sitemap.xml']);
mkdirSync(out);
const pack = name => execFileSync('tar', ['--sort=name','--format=gnu','--mtime=@0',
  '--owner=0','--group=0','--numeric-owner','--mode=u=rwX,go=rX',
  '-cf',join(out,name),'-C',root,'.'], {env:{PATH:process.env.PATH,LC_ALL:'C'}});
pack('site.tar');
pack('repeat.tar');
const sha256 = hash(join(out,'site.tar'));
assert.equal(hash(join(out,'repeat.tar')),sha256);
mkdirSync(restored);
execFileSync('tar',['-xf',join(out,'site.tar'),'-C',restored]);
assert.deepEqual(inventory(restored),files);
writeFileSync(join(out,'manifest.json'),JSON.stringify({revision,sha256,files},null,2)+'\n');
console.log('Verified loopback package',revision,sha256,Object.keys(files).length,'files');
