// Synthetic test: no device or real session. Set PLAYWRIGHT_MODULE and BROWSER_EXE.
const assert=require("node:assert/strict"), fs=require("node:fs"), path=require("node:path");
const { chromium }=require(process.env.PLAYWRIGHT_MODULE||"playwright-core");
const html=fs.readFileSync(path.join(__dirname,"../Center/companion.html"),"utf8");
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.BROWSER_EXE,headless:true});
 try {
 for(const mode of ["dashboard","remote","drop","gallery","clipboard"]){
  for(const width of [320,393,768]){
   const page=await browser.newPage({viewport:{width,height:800}});
   const posts=[]; const errors=[];page.on("pageerror",e=>errors.push(String(e)));
   await page.route("https://hsuite.test/**",async route=>{
     const url=new URL(route.request().url()),p=url.pathname;
     if(p==="/")return route.fulfill({contentType:"text/html; charset=utf-8",body:html});
     if(p==="/session"||p==="/pair")return route.fulfill({json:{mode,names: mode==="gallery"||mode==="drop"?["synthetic-file.txt"]:[]}});
     if(route.request().method()==="POST")posts.push([p,route.request().headers()["x-hsuite"]]);
     return route.fulfill({body:p==="/clip/read"?"fixture text":"ok"});
   });
   await page.goto("https://hsuite.test/");await page.waitForFunction(()=>document.querySelector("#title").textContent!=="\u0647\u0645\u0631\u0627\u0647 \u0631\u0627\u06cc\u0627\u0646\u0647");
   assert.equal(await page.locator("html").getAttribute("dir"),"rtl");
   assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
   if(mode==="remote"){assert.equal(await page.locator("button").count(),6);for(const b of await page.locator("button").all()){assert.ok((await b.boundingBox()).height>=48);await b.click()} assert.deepEqual(posts,Array.from({length:6},(_,i)=>["/control/"+(i+1),"1"]));}
   if(mode==="drop")assert.equal(await page.getByRole("link").getAttribute("href"),"/file/0");
   if(mode==="gallery")assert.equal(await page.locator("img").getAttribute("alt"),"synthetic-file.txt");
   if(mode==="clipboard"){await page.locator("textarea").fill("test");await page.locator("button").nth(0).click();await page.locator("button").nth(1).click();assert.equal(await page.locator("textarea").inputValue(),"fixture text");assert.deepEqual(posts,[["/clip/write","1"],["/clip/read","1"]])}
   assert.deepEqual(errors,[]);
   if(process.env.QA_SCREENSHOTS&&width===393)await page.screenshot({path:path.join(process.env.QA_SCREENSHOTS,mode+".png"),fullPage:true});
   await page.close();
   console.log("PASS",mode,width);
  }
 }
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exit(1)});
