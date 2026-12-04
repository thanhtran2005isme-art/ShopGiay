const {spawnSync}=require('node:child_process');
const cli=require.resolve('@playwright/test/cli');
(async()=>{for(const url of ['http://127.0.0.1:5000/api/health','http://127.0.0.1:5517/home.html']){const r=await fetch(url);if(!r.ok)throw Error('Start FE/BE first: '+url);}
 const r=spawnSync(process.execPath,[cli,'test','tests/e2e/api-integration.spec.js','tests/e2e/admin-routing.spec.js','tests/e2e/no-qa.spec.js','tests/e2e/ui-tokens.spec.js','--workers=1'],{stdio:'inherit',env:{...process.env,SHOPGIAY_REUSE_SERVER:'1'}});process.exitCode=r.status??1;
})().catch(e=>{console.error(e.message);process.exitCode=1});
