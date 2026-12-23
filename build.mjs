import {execFileSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {copyFileSync, existsSync, mkdirSync, readFileSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const run = (exe,...args) => execFileSync(exe,args,{stdio:'inherit'});
const icon = readFileSync('InnerCircle.ico');
const sizes = new Set();
for (let i = 0; i < icon.readUInt16LE(4); i++) {
    const entry = 6 + 16 * i;
    const size = icon[entry] || 256;
    const start = icon.readUInt32LE(entry + 12);
    if (start + icon.readUInt32LE(entry + 8) > icon.length ||
        icon.toString('ascii', start + 1, start + 4) !== 'PNG' ||
        icon.readUInt32BE(start + 16) !== size || icon.readUInt32BE(start + 20) !== size)
        throw new Error('Invalid InnerCircle.ico frame');
    sizes.add(size);
}
for (const size of [16,20,24,28,32,40,48,64,96,128,256])
    if (!sizes.has(size)) throw new Error('Missing icon size ' + size);
const csc = join(process.env.WINDIR,'Microsoft.NET','Framework64','v4.0.30319','csc.exe');
for (const dir of ['packages','bin','obj']) mkdirSync(dir,{recursive:true});
const version = '1.0.4370.26';
const pkg = 'packages/webview.zip';
if (!existsSync(pkg)) run('curl.exe','-fsSLo',pkg,
    'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/'+version+'/microsoft.web.webview2.'+version+'.nupkg');
if (createHash('sha256').update(readFileSync(pkg)).digest('hex') !==
    '1c0dacac84b70109b3fd42f90c53a0ba942abc3a87590d7a4e0ccd86e4a06cf4')
    throw Error('Unexpected WebView2 checksum');
run('tar.exe','-xf',pkg,'-C','packages');
const libs = ['Core','WinForms'].map(name=>'Microsoft.Web.WebView2.'+name+'.dll');
for (const lib of libs) copyFileSync('packages/lib/net462/'+lib,'bin/'+lib);
copyFileSync('app.config','bin/InnerCircle.exe.config');
copyFileSync('packages/runtimes/win-x64/native/WebView2Loader.dll','bin/WebView2Loader.dll');
const flags = ['/nologo','/platform:x64','/optimize+','/codepage:65001'];
run(csc,...flags,'/out:obj\\OriginTests.exe','Origin.cs','Feedback.cs',join('tests','OriginTests.cs'));
run('obj/OriginTests.exe');
run(csc,...flags,'/target:winexe','/win32manifest:app.manifest','/out:bin\\InnerCircle.exe','/win32icon:InnerCircle.ico',
    ...libs.map(lib=>'/reference:'+join('bin',lib)),'Origin.cs','Program.cs','CallPip.cs','Tray.cs','DesktopCard.cs',join('tests','CardCheck.cs'),'Theme.cs','Feedback.cs',join('tests','TrayCheck.cs'),join('tests','DpiCheck.cs'));
for (const name of ['LICENSE','NOTICE']) copyFileSync('packages/'+name+'.txt','bin/WebView2-'+name+'.txt');
run('powershell.exe','-NoProfile','-NonInteractive','-Command',
    "Compress-Archive -Path bin/*.exe,bin/*.config,bin/*.dll,bin/WebView2-*.txt -DestinationPath obj/Client.zip -Force");
run(csc,...flags,'/target:winexe','/out:obj\\InnerCircle-Portable.exe','/win32icon:InnerCircle.ico',
    '/reference:System.IO.Compression.dll','/resource:obj\\Client.zip,Client.zip','Portable.cs');

run('bin/InnerCircle.exe','--check-card');
run('bin/InnerCircle.exe','--check-tray');
run('bin/InnerCircle.exe','--check-dpi');
run('obj/InnerCircle-Portable.exe','--check-dpi');

const compiler = 'packages/tools/ISCC.exe';
const inno = 'packages/inno.zip';
if (!existsSync(inno)) run('curl.exe','-fsSLo',inno,
    'https://api.nuget.org/v3-flatcontainer/tools.innosetup/6.7.3/tools.innosetup.6.7.3.nupkg');
if (createHash('sha256').update(readFileSync(inno)).digest('hex') !==
    'f780898e402ff80612cc8d9fcb8c6e02932bd1cb4c900ffdaa31f9341cfb49f4')
    throw Error('Unexpected Inno Setup checksum');
run('tar.exe','-xf',inno,'-C','packages','tools');
run(compiler,'/Q','setup.iss');
