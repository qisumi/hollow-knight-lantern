"""Install the local macOS Lantern mod or restore an earlier release."""
import hashlib, json, os, pathlib, plistlib, stat, subprocess, sys, tempfile
P = pathlib.Path
here = P(__file__).resolve().parent
contents = P.home() / 'Library/Application Support/Steam/steamapps/common/Hollow Knight/hollow_knight.app/Contents'
backup = here.parent / '本机备份'
dll_hash = '5d797474342af923b5d5f7811a08fa5e183c5ad33cdd9ce77210520ada0af5af'
geo_hash = '1d10a76d5ab7ba3ec5bb5aa16521d3fa95116cbfb3e03a82c6c1b7f46604836e'
bench_hash = '12bb97094322c32008f0ae6719f38c577f534c55d2aadc8f50ca27df5da8ed70'
prior_hash = 'c9c31ca22029b954900b09683af8e77707bcb89b9c94eba6b798868eb508a622'
map_hash = '477cb186a39f33ba4273dabed720ab2a81636f14ac0a474bc773a71dde7dd7cf'
legacy_hash = 'dd0e6146d72009c3e3c5291863d1f744eca48e3487130a98a44aad85bf2b166e'
previous_hash = 'efd7951c716c3005151126540013cd24c98fe4816f9bf680b95a855a1928d62b'
game_hash = '7ea3415ccc5c1b7c7101d958043d564de19d4be2cd37283ced5d63770f2cfd78'
manifests = {
 'ScriptingAssemblies.json':'73eef92662c1291970c30b00e58b4c33cc6b9b4eec32aea76f10a0cc94458358',
 'RuntimeInitializeOnLoads.json':'ed10723627e749247e064f7afd2e13c884db25a493a82027a5b553acb6228460'
}
def digest(data): return hashlib.sha256(data).hexdigest()
def require(test, message):
    if not test: raise RuntimeError(message)
def put(path, data, mode):
    require(not path.is_symlink(),'文件为符号链接，已停止。')
    if data is None:
        if path.exists():path.unlink()
        return
    with tempfile.NamedTemporaryFile(dir=path.parent,delete=False) as f:
        tmp=P(f.name)
        f.write(data)
        f.flush()
        os.fsync(f.fileno())
    try:
        tmp.chmod(mode)
        os.replace(tmp,path)
    finally:
        if tmp.exists():tmp.unlink()
def patch(name, data):
    obj=json.loads(data)
    if name=='ScriptingAssemblies.json':
        obj['names'].append('Lantern.dll')
        obj['types'].append(16)
    else:
        obj['root'].append(dict(assemblyName='Lantern',nameSpace='Wayfinder',className='Loader',
                                 methodName='Load',loadTypes=0,isUnityClass=False))
    return json.dumps(obj,separators=(',',':')).encode()
def manage(app, base, action):
    require(action in ('install','classic','benches','previous','lastmap','rollback','restore','status'),'参数错误。')
    root=app/'Resources/Data'
    lib=root/'Managed/Lantern.dll'
    check=root/'Managed/Assembly-CSharp.dll'
    require(plistlib.loads((app/'Info.plist').read_bytes())['CFBundleShortVersionString']=='1.5.12620',
            '游戏更新了。本工具仅支持 Mac 版 1.5.12620，已停止。')
    require(not lib.is_symlink(),'组件路径已被占用。')
    require(not base.is_symlink(),'备份路径异常。')
    old={lib:lib.read_bytes() if lib.exists() else None}
    versions={previous_hash:'1.0',legacy_hash:'1.1',map_hash:'1.2',prior_hash:'1.3',bench_hash:'1.3.1',geo_hash:'1.3.2',dll_hash:'1.4.0'}
    current=versions.get(digest(old[lib])) if old[lib] is not None else None
    require(old[lib] is None or current,'检测到另一个同名组件，未覆盖。')
    mod=None
    if action in ('install','classic','benches','previous','lastmap','rollback'):
        require(digest(check.read_bytes())==game_hash,'游戏程序集已变动，已停止。')
        if action in ('rollback','lastmap','previous','benches','classic'):
            require(current in ('1.1','1.2','1.3','1.3.1','1.3.2','1.4.0'),'请先安装手札，再切换版本。')
            if action=='classic':
                source,expected=here/'Lantern-1.3.2.dll',geo_hash
            elif action=='benches':
                source,expected=here/'Lantern-1.3.1.dll',bench_hash
            elif action=='previous':
                source,expected=here/'Lantern-1.3.dll',prior_hash
            elif action=='lastmap':
                source,expected=here/'Lantern-1.2.dll',map_hash
            else:
                source,expected=here/'Lantern-1.1.dll',legacy_hash
        else:
            source,expected=here/'Lantern.dll',dll_hash
        require(not source.is_symlink(),'安装包组件路径异常。')
        mod=source.read_bytes()
        require(digest(mod)==expected,'安装包组件校验失败。')
    new={lib:mod}
    modes={lib:0o644}
    copies={}
    states=[]
    for name,sha in manifests.items():
        live=root/name
        saved=base/name
        require(not live.is_symlink() and not saved.is_symlink(),'清单路径异常。')
        old[live]=live.read_bytes()
        modes[live]=stat.S_IMODE(live.stat().st_mode)
        if saved.exists():
            original=saved.read_bytes()
        else:
            original=old[live]
            copies[saved]=original
        require(digest(original)==sha,'原始清单校验失败，已停止。请检查游戏版本、备份或其他 Mod。')
        changed=patch(name,original)
        require(old[live] in (original,changed),'清单已被其他程序更新，已停止，避免覆盖。')
        states.append(old[live]==changed)
        new[live]=original if action=='restore' else changed
    if action in ('rollback','lastmap','previous','benches','classic'):
        require(all(states),'加载清单不完整，未回退。可先运行「重新安装」。')
    if action=='status':
        if all(states) and current:
            print(f'寻路手札 {current} 已安装，两个加载清单和 DLL 校验通过。')
            if current!='1.4.0':print('可运行「重新安装」升级至 1.4.0。')
        elif not any(states) and not old[lib]:
            print('寻路手札未安装。')
        else:
            print('寻路手札未完整安装。')
        return
    if action=='install':
        base.mkdir(mode=0o700,exist_ok=True)
        for path,data in copies.items():
            put(path,data,0o600)
            require(path.read_bytes()==data,'备份失败。')
    changes=[]
    try:
        order=list(new)
        if action=='restore': order.reverse()
        for path in order:
            if old[path]==new[path]:continue
            require((path.read_bytes() if path.exists() else None)==old[path],'操作期间游戏文件发生变化。')
            put(path,new[path],modes[path]);changes.append(path)
        for path,val in new.items():
            require((path.read_bytes() if path.exists() else None)==val,'写入校验失败。')
    except BaseException:
        for path in reversed(changes):put(path,old[path],modes[path])
        raise
    print({
        'install':'已安装《寻路手札》1.4.0。读档后进入「暂停 → 选项 → 寻路手札」，也可按 G 或轻按左摇杆。',
        'classic':'已切回《寻路手札》1.3.2，保留长椅历史与旅途设置。运行「重新安装」可升级至 1.4.0。',
        'benches':'已切回《寻路手札》1.3.1，保留长椅历史，死亡时沿用原版吉欧规则。',
        'previous':'已切回《寻路手札》1.3，长椅会按到访记录推断。已保存的长椅记录仍会保留。',
        'lastmap':'已切回《寻路手札》1.2 新地图。双击「重新安装」升级至 1.4.0。',
        'rollback':'已切回《寻路手札》1.1 旧地图，保留手柄和暂停界面。运行「重新安装」可切回 1.4.0。',
        'restore':'已移除《寻路手札》，原版清单已通过校验。存档保持不变。'
    }[action])
if __name__=='__main__':
    try:
        action=sys.argv[1] if len(sys.argv)>1 else 'status'
        if action!='status':
            r=subprocess.run(['/usr/bin/pgrep','-x','Hollow Knight'],capture_output=True)
            require(r.returncode==1,'请完全退出《空洞骑士》后再试。')
        manage(contents,backup,action)
    except Exception as e:
        print('操作未完成。',e,file=sys.stderr)
        sys.exit(1)
