const {spawnSync}=require('node:child_process');
const cli=require.resolve('@playwright/test/cli');
(async()=>{const health=await fetch('http://127.0.0.1:5000/api/health');if(!health.ok||(await health.json()).environment!=='test')throw Error('Stop run.bat and start run-test.bat before running integration tests.');const web=await fetch('http://127.0.0.1:5517/home.html');if(!web.ok)throw Error('Start frontend first.');
 const r=spawnSync(process.execPath,[cli,'test','tests/e2e/api-integration.spec.js','tests/e2e/admin-routing.spec.js','tests/e2e/no-qa.spec.js','tests/e2e/ui-tokens.spec.js','tests/e2e/business-09.spec.js','tests/e2e/retail-copy.spec.js','tests/e2e/catalog-retail.spec.js','tests/e2e/retail-09g.spec.js','tests/e2e/aftersales-09g.spec.js','--workers=1',...(process.argv.includes('--ui')?['--ui']:[])],{stdio:'inherit',env:{...process.env,SHOPGIAY_REUSE_SERVER:'1'}});process.exitCode=r.status??1;
})().catch(e=>{console.error(e.message);process.exitCode=1});
