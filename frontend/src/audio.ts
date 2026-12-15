import {Component, computed, signal, OnDestroy, inject, effect} from '@angular/core';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {ActivatedRoute, RouterLink} from '@angular/router';
import {BOOK_TEXTS, TextBook, TextPage} from './book-text.generated.js';
import {TinoApi} from './api.js';
import {storyCoverUrl} from './book-covers.js';

interface Passage {
  id:string;
  chapter:number;
  title:string;
  page:number;
  image:string;
  line:string;
  setting:string;
}

function narration(page:TextPage){return [...page.paragraphs,...(page.quote?[page.quote]:[])].join(' ');}

@Component({selector:'app-audio',standalone:true,imports:[RouterLink],templateUrl:'./audio.html',styleUrl:'./audio.css'})
export class Audio implements OnDestroy {
  api=inject(TinoApi);
  books=Object.values(BOOK_TEXTS);
  fullTexts=signal<Record<string,TextBook>>({});
  bookId=signal(this.books[0].id);
  book=computed(()=>(!this.previewOnly()?this.fullTexts()[this.bookId()]:undefined)??BOOK_TEXTS[this.bookId()]??this.books[0]);
  cover=computed(()=>storyCoverUrl(this.bookId()));
  chapters=computed(()=>this.book().chapters);
  passages=computed<Passage[]>(()=>this.book().pages.map((page,index)=>{
    const number=index+1;
    const chapter=this.book().chapters.slice().reverse().find(item=>number>=item.start&&number<=item.end);
    return {id:this.bookId()+'-page-'+number,chapter:chapter?.number??1,title:page.heading,page:number,image:storyCoverUrl(this.bookId()),line:narration(page),setting:chapter?.title??this.book().title};
  }));
  i=signal(0);playing=signal(false);rate=signal(1);captions=signal(true);
  voices=signal<SpeechSynthesisVoice[]>([]);voice=signal('');voiceStyle=signal<'woman'|'man'>('woman');notice=signal('');
  scene=computed(()=>this.passages()[Math.min(this.i(),this.passages().length-1)]??this.passages()[0]);
  items=computed(()=>this.passages().filter(passage=>passage.chapter===this.scene().chapter));
  private loadingBooks=new Set<string>();
  private previewOnly=signal(false);
  gen=0;

  constructor(route:ActivatedRoute){
    route.queryParamMap.pipe(takeUntilDestroyed()).subscribe(params=>{
      this.previewOnly.set(params.get('preview')==='1');
      this.pause();
      this.i.set(Math.min(this.loadIndex(this.bookId()),this.passages().length-1));
      this.notice.set('');
    });
    route.paramMap.pipe(takeUntilDestroyed()).subscribe(params=>{
      const requested=params.get('slug');
      const id=requested&&BOOK_TEXTS[requested]?requested:this.books[0].id;
      this.pause();
      this.bookId.set(id);
      this.i.set(Math.min(this.loadIndex(id),this.passages().length-1));
      this.notice.set('');
    });
    effect(()=>{const user=this.api.user();const id=this.bookId();if(this.previewOnly()||!user){this.fullTexts.set({});this.loadingBooks.clear();this.notice.set('Listen to the free audio preview.');return;}void this.loadFullBook(id);});
    try{const saved=localStorage.getItem('tino.audio.voiceStyle');if(saved==='woman'||saved==='man')this.voiceStyle.set(saved)}catch{}
    if(this.ok){this.load();speechSynthesis.addEventListener('voiceschanged',this.load)}
  }

  private loadIndex(id:string){try{const n=Number(localStorage.getItem('tino.audio.'+id+'.index'));if(Number.isInteger(n)&&n>=0)return n;}catch{}return 0;}
  private async loadFullBook(id:string){const user=this.api.user();if(!user)return;const slug=id==='tawanda-story'?'if-only-i-had-known':id==='debt-ocean'?'the-debt-deeper-than-an-ocean':'';if(!slug)return;const key=user.id+':'+id;if(this.loadingBooks.has(key)||this.fullTexts()[id])return;this.loadingBooks.add(key);try{const entitlement=await this.api.entitlement(slug);if(!entitlement.hasAccess){this.notice.set('Listen to the free audio preview.');return;}const book=await this.api.fullText(slug);if(this.previewOnly()||this.api.user()?.id!==user.id||this.bookId()!==id)return;this.fullTexts.update(items=>({...items,[id]:book}));this.i.set(Math.min(this.loadIndex(id),book.pages.length-1));this.notice.set('Full audio edition unlocked for this account.');}catch{this.notice.set('Listen to the free audio preview.');}finally{this.loadingBooks.delete(key);}}
  private saveIndex(){try{localStorage.setItem('tino.audio.'+this.bookId()+'.index',String(this.i()))}catch{}}
  get ok(){return typeof window!=='undefined'&&'speechSynthesis'in window}
  load=()=>{const voices=speechSynthesis.getVoices();this.voices.set(voices);if(!this.voice()&&voices.length){const matching=voices.find(voice=>this.voiceFitsStyle(voice,this.voiceStyle()));this.voice.set(matching?.name||voices.find(voice=>voice.lang.toLowerCase().startsWith('en'))?.name||voices[0].name)}};
  play(){if(!this.ok){this.notice.set('Speech playback is unavailable in this browser.');return}if(this.playing())return;this.playing.set(true);this.say(this.i())}
  pause(){this.playing.set(false);this.gen++;if(this.ok)speechSynthesis.cancel()}
  toggle(){this.playing()?this.pause():this.play()}
  say(i:number){if(!this.playing())return;if(i>=this.passages().length){this.pause();this.notice.set('End of this audio book.');return}this.i.set(i);this.saveIndex();const passage=this.passages()[i];const utterance=new SpeechSynthesisUtterance(passage.line),generation=this.gen;utterance.rate=this.rate();const voice=this.voices().find(item=>item.name===this.voice());if(voice)utterance.voice=voice;utterance.onend=()=>{if(generation===this.gen&&this.playing())this.say(i+1)};utterance.onerror=()=>{if(generation===this.gen){this.pause();this.notice.set('Voice playback stopped. Try another voice.')}};speechSynthesis.speak(utterance)}
  seek(i:number){this.pause();this.i.set(Math.max(0,Math.min(this.passages().length-1,i)));this.saveIndex()}
  chapter(number:number){const index=this.passages().findIndex(passage=>passage.chapter===number);if(index>=0)this.seek(index)}
  private voiceFitsStyle(voice:SpeechSynthesisVoice,style:'woman'|'man'){
    const name=voice.name.toLowerCase();
    const woman=/\b(aria|jenny|zira|samantha|victoria|karen|susan|hazel|serena|ava|emma|olivia|female|woman|girl|heera|kalpana)\b/.test(name);
    const man=/\b(guy|david|mark|alex|daniel|james|george|richard|male|man|boy|rishi|thomas)\b/.test(name);
    return style==='woman'?woman:man;
  }
  voicesForStyle(){const matching=this.voices().filter(voice=>this.voiceFitsStyle(voice,this.voiceStyle()));return matching.length?matching:this.voices().filter(voice=>voice.lang.toLowerCase().startsWith('en'))}
  onVoiceStyle(e:Event){const style=(e.target as HTMLSelectElement).value as 'woman'|'man';this.voiceStyle.set(style);try{localStorage.setItem('tino.audio.voiceStyle',style)}catch{}const matching=this.voices().filter(voice=>this.voiceFitsStyle(voice,style));const next=matching[0]||this.voices().find(voice=>voice.lang.toLowerCase().startsWith('en'));if(next)this.voice.set(next.name);this.notice.set(matching.length?`Switched to a ${style} narrator. Voice quality depends on your browser and device.`:'This browser does not identify voice gender for its installed voices. Choose the closest match in Available voice.');if(this.playing()){this.pause();this.play()}}
  onVoice(e:Event){this.voice.set((e.target as HTMLSelectElement).value);if(this.playing()){this.pause();this.play()}}
  onRate(e:Event){this.rate.set(Number((e.target as HTMLSelectElement).value));if(this.playing()){this.pause();this.play()}}
  ngOnDestroy(){this.pause();if(this.ok)speechSynthesis.removeEventListener('voiceschanged',this.load)}
}

