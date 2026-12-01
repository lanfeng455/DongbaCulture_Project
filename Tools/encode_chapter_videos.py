from pathlib import Path
import csv, json, subprocess, sys, shutil, os
root=Path(sys.argv[1] if len(sys.argv)>1 else 'Verification/chapter-videos-20261201').resolve()
ffmpeg=os.environ.get('FFMPEG') or shutil.which('ffmpeg')
if not ffmpeg: raise RuntimeError('Set FFMPEG to the executable path or put ffmpeg on PATH.')
titles={'01a-snakes-guidance':'两蛇分开后的指引','01b-snakes-walk-out':'开路对白与自行离场','02-fox-direct-feeding':'狐狸绕行与直接衔接分食','03-southwest-clue':'西南树丛线索','04-chestnut-push-feedback':'板栗推动变色与恢复','05-golden-grain-and-exit':'金粮、告别与步行离场','06-fourth-hill-arrival':'第四座山入场台词','07-bird-walk-out':'神鸟告别后自行离场'}
clips=[]
for name,title in titles.items():
    folder=root/name
    retake=root/'snakes-retake'/name
    if (retake/'capture-metrics.txt').exists(): folder=retake
    if not (folder/'frames.csv').exists(): continue
    out=folder/'preview.mp4'
    frames=sorted((int(i),float(t)) for i,t in csv.reader((folder/'frames.csv').open()))
    if len(frames)<15: raise RuntimeError(f'{name}: too few frames')
    metrics={}
    for line in (folder/'capture-metrics.txt').read_text(encoding='utf-8-sig').splitlines():
        if '=' in line:
            k,v=line.split('=',1);metrics[k.strip()]=v.strip()
    duration=float(metrics.get('seconds',metrics.get('elapsedSeconds',frames[-1][1]+1/30)))
    if duration<frames[-1][1]: duration=frames[-1][1]+1/30
    lines=['ffconcat version 1.0']
    for idx,(i,t) in enumerate(frames):
        file=folder/'frames'/f'{i:05}.bmp'
        if not file.exists(): raise FileNotFoundError(file)
        end=frames[idx+1][1] if idx+1<len(frames) else duration
        start=t if idx else 0
        lines += [f"file '{file.as_posix()}'", 'option framerate 1000', f'duration {max(.0001,end-start):.8f}']
    lines.extend([f"file '{(folder/'frames'/f'{frames[-1][0]:05}.bmp').as_posix()}'", 'option framerate 1000'])
    listing=folder/'frames.ffconcat';listing.write_text('\n'.join(lines)+'\n',encoding='utf-8')
    if not out.exists() or not (folder/'encoding-v2.txt').exists():
        temporary=out.with_name('preview.encoding.mp4')
        args=[ffmpeg,'-hide_banner','-y','-safe','0','-f','concat','-i',str(listing),'-i',str(folder/'game-mix.wav'),'-vf','vflip,fps=30','-c:v','libx264','-crf','18','-preset','veryfast','-pix_fmt','yuv420p','-c:a','aac','-ac','2','-ar','48000','-b:a','160k','-t',str(duration),'-movflags','+faststart',str(temporary)]
        r=subprocess.run(args,capture_output=True,text=True,encoding='utf-8',errors='replace')
        (folder/'encode.log').write_text(r.stderr,encoding='utf-8')
        if r.returncode: raise RuntimeError(r.stderr[-2000:])
        temporary.replace(out)
        (folder/'encoding-v2.txt').write_text('1000 Hz image timebase; wall timestamps; 30 fps output; atomic completed-file replacement.\n',encoding='utf-8')
    clips.append({'name':name,'title':title,'path':str(out),'duration':duration,'captured_frames':len(frames),'metrics':metrics})
    print(name,round(duration,2),len(frames),flush=True)
(root/'video-index.json').write_text(json.dumps(clips,ensure_ascii=False,indent=2),encoding='utf-8')
if len(clips)==len(titles):
    listing=root/'clips.ffconcat';listing.write_text('ffconcat version 1.0\n'+'\n'.join("file '"+Path(c['path']).as_posix()+"'" for c in clips)+'\n',encoding='utf-8')
    metadata=[';FFMETADATA1','title=本轮修改演示（正常速度实机）'];elapsed=0
    for c in clips:
        metadata += ['[CHAPTER]','TIMEBASE=1/1000',f'START={round(elapsed*1000)}',f'END={round((elapsed+c["duration"])*1000)}','title='+c['title']];elapsed+=c['duration']
    meta=root/'chapters.ffmeta';meta.write_text('\n'.join(metadata)+'\n',encoding='utf-8')
    out=root/'本轮修改演示.mp4'
    r=subprocess.run([ffmpeg,'-hide_banner','-y','-safe','0','-f','concat','-i',str(listing),'-i',str(meta),'-map_metadata','1','-map_chapters','1','-c:v','copy','-af','aresample=async=1','-c:a','aac','-b:a','160k','-movflags','+faststart',str(out)],capture_output=True,text=True,encoding='utf-8',errors='replace')
    (root/'combined-encode.log').write_text(r.stderr,encoding='utf-8')
    if r.returncode:raise RuntimeError(r.stderr[-2000:])
    print('COMPLETE',out,round(elapsed,2),flush=True)
