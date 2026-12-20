import { DOCUMENT } from '@angular/common';
import { updateSearchMetadata } from './search-metadata.js';
import {Audio} from './audio.js';
import {Animation} from './animation.js';
import {BOOK_TEXTS, TextBook, TextPage} from './book-text.generated.js';
import {StoryBackdrop} from './story-backdrop.js';
import {TinoApi} from './api.js';
import {storyCoverUrl} from './book-covers.js';
import { bootstrapApplication } from '@angular/platform-browser';
import { Component, Injectable, signal, computed, inject, isDevMode, HostListener, effect } from '@angular/core';
import { provideRouter, Router, RouterLink, RouterOutlet, NavigationEnd, ActivatedRoute } from '@angular/router';
import { provideServiceWorker } from '@angular/service-worker';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

interface Story {  id:string; title:string; slug:string; synopsis:string; theme:string; tag:string; sample:boolean; pageCount?:number; contentReady?:boolean;  }
type StoryEdition = {
 author?: string; hasAnimation?: boolean; hasIllustrated?: boolean; editionDescription: string;
 previewDescription: string; readDescription: string;
};
const storyEditions: Readonly<Record<string, StoryEdition>> = {
 'tawanda-story': {
   author: 'Tinotenda Mutamiri', hasAnimation: true, hasIllustrated: true,
   editionDescription: '21 illustrated pages',
   previewDescription: 'Read two illustrated or text pages for free. Full illustrated access is checked against your account.',
   readDescription: 'Try the opening illustrated pages or read the same preview as text.',
 },
 'debt-ocean': {
   author: 'Tinotenda Mutamiri', hasIllustrated: true, editionDescription: '17 illustrated pages',
   previewDescription: 'Read two illustrated or text pages for free. Full access is checked against your account.',
   readDescription: 'Read the opening pages free, in the illustrated or text edition.',
 },
 'gold-diamonds': {
   editionDescription: 'One-page text preview',
   previewDescription: 'The first page is available to preview. The remaining pages have not been published.',
   readDescription: 'Read the first page as text.',
 },
};

 const providedStories:Story[] = [
 {id:'tawanda-story',slug:'if-only-i-had-known',title:'The Last Ordinary Moment',synopsis:'A journey back home. A family finding its way to forgiveness. And a reminder that the stories we inherit can change the lives we build.',theme:'earth',tag:'Family & belonging',sample:false,pageCount:21,contentReady:true},
 {id:'debt-ocean',slug:'the-debt-deeper-than-an-ocean',title:'The Debt Deeper Than an Ocean',synopsis:'An illustrated story about Tawanda, a boy who learns that gratitude is a way of life. A story of honouring parents, kindness, honesty and the quiet sacrifices that carry a family forward.',theme:'ocean',tag:'Gratitude',sample:false,pageCount:17,contentReady:true},
 {id:'gold-diamonds',slug:'in-search-of-gold-we-lost-diamonds',title:'In Search of Gold, We Lost Diamonds',synopsis:'A peaceful village leaves home in pursuit of gold, only to discover that wealth can cost time with family, friendships, peace and the simple blessings that made life happy.',theme:'gold',tag:'Choices & consequences',sample:false,pageCount:1,contentReady:false}
];
@Injectable({providedIn:'root'}) class Stories {
 api=inject(TinoApi); all=signal<Story[]>(providedStories); status=signal('Loading the published catalogue.'); query=signal(''); saved=signal<string[]>(this.load('tino.saved',[])); cart=signal<string[]>(this.load('tino.cart',[])); entitlements=signal<string[]>([]); fullTexts=signal<Record<string,TextBook>>({}); page=signal<number>(this.load('tino.page',2)); notice=signal('');
 constructor(){effect(()=>{const user=this.api.user();if(!user){this.entitlements.set([]);this.fullTexts.set({});return;}this.fullTexts.set({});void this.loadEntitlements(user.id);});void this.refresh();}
 load<T>(key:string,fallback:T):T {try{const value=JSON.parse(localStorage.getItem(key)||'null');if(key==='tino.saved'||key==='tino.cart')return (Array.isArray(value)&&value.every(item=>typeof item==='string')?value:fallback) as T;return (Number.isInteger(value)&&value>=1&&value<=21?value:fallback) as T;}catch{return fallback;}}
 persist(key:string,value:unknown){try{localStorage.setItem(key,JSON.stringify(value));}catch{this.notice.set('Browser storage is unavailable. Your changes will last for this visit.');}}
 async refresh(){this.status.set('Loading the published catalogue.');try{const response=await this.api.stories();const available=response.items.flatMap(item=>{const supplied=providedStories.find(book=>book.slug===item.slug);return supplied?[{...supplied,title:item.title,synopsis:item.synopsis,contentReady:item.isForSale}]:[];});this.all.set(available);this.status.set(available.length?'Published books from the library catalogue':'The library catalogue has no published books yet.');const user=this.api.user();if(user)void this.loadEntitlements(user.id);}catch{this.all.set(providedStories);this.status.set('The catalogue is unavailable. Please try again later.');}}
 async loadEntitlements(userId:string){const slugs=this.all().filter(book=>book.contentReady===true).map(book=>book.slug);const results=await Promise.all(slugs.map(async slug=>{try{return await this.api.entitlement(slug);}catch{return null;}}));if(this.api.user()?.id!==userId)return;const entitled=results.filter(result=>result?.hasAccess).map(result=>result!.slug);this.entitlements.set(entitled.map(slug=>providedStories.find(book=>book.slug===slug)?.id).filter((id):id is string=>!!id));const texts=await Promise.all(entitled.map(async slug=>{try{return [slug,await this.api.fullText(slug)] as const;}catch{return null;}}));if(this.api.user()?.id!==userId)return;const mapped:Record<string,TextBook>={};for(const entry of texts){if(!entry)continue;const book=providedStories.find(item=>item.slug===entry[0]);if(book)mapped[book.id]=entry[1];}this.fullTexts.set(mapped);}
 toggle(id:string){this.saved.update(items=>items.includes(id)?items.filter(value=>value!==id):[...items,id]);this.persist('tino.saved',this.saved());}
 addToCart(id:string){const book=this.all().find(item=>item.id===id);if(!book||book.contentReady===false||this.hasAccess(id)){this.notice.set('This title is not available for purchase yet.');return;}if(!this.cart().includes(id)){this.cart.update(items=>[...items,id]);this.persist('tino.cart',this.cart());}}
 removeFromCart(id:string){this.cart.update(items=>items.filter(item=>item!==id));this.persist('tino.cart',this.cart());}
 hasAccess(id:string){return this.entitlements().includes(id)||(this.api.user()?.isAdministrator===true&&storyEditions[id]?.hasIllustrated===true);}
 accessibleCount(){return this.all().filter(book=>this.hasAccess(book.id)).length;}
 coverImage(id:string){return storyCoverUrl(id);}
 hasText(id:string){return !!BOOK_TEXTS[id];}
 hasAudio(id:string){return !!BOOK_TEXTS[id];}
 hasPictures(id:string){return storyEditions[id]?.hasIllustrated===true;}
 canReadPictures(id:string){return this.hasPictures(id);}
 bookPageUrl(slug:string,page:number){return this.api.apiBase+'/media/'+encodeURIComponent(slug)+'/pages/'+page;}
 turn(page:number){const safe=Math.max(1,Math.min(21,page));this.page.set(safe);this.persist('tino.page',safe);}
}
@Component({selector:'app-experience',standalone:true,imports:[RouterLink,StoryBackdrop],templateUrl:'./experience.html'})
class Experience {
 store=inject(Stories);router=inject(Router);url=signal(this.router.url);font=signal(21);
 routePath=computed(()=>this.router.parseUrl(this.url()).root.children['primary']?.segments.map(segment=>segment.path)??[]);
 section=computed(()=>this.routePath()[0]||'home');
 detailStory=computed(()=>{
   const story=this.store.all().find(book=>book.slug===this.routePath()[1]);
   return story?{...story,...storyEditions[story.id]}:null;
 });
 themeFilter=signal('');
 themes=computed(()=>Array.from(new Set(this.store.all().map(story=>story.tag))));
 filtered=computed(()=>this.store.all()
   .filter(story=>this.section()!=='library'||this.store.hasAccess(story.id))
   .filter(story=>this.section()!=='explore'||!this.themeFilter()||story.tag===this.themeFilter())
   .filter(story=>[story.title,story.synopsis,story.tag,storyEditions[story.id]?.author].join(' ').toLowerCase().includes(this.store.query().trim().toLowerCase()))
   .map(story=>({...story,...storyEditions[story.id]})));
 cartItems=computed(()=>this.store.cart().map(id=>this.store.all().find(s=>s.id===id)).filter((s):s is Story=>!!s));
 mode=computed<'picture'|'text'>(()=>this.routePath()[2]!=='text'&&this.detailStory()?.hasIllustrated?'picture':'text');
 explicitPreview=computed(()=>this.router.parseUrl(this.url()).queryParams['preview']==='1');
 readerFull=computed(()=>{
   const book=this.detailStory();
   if(!book||this.explicitPreview()||!this.store.hasAccess(book.id))return false;
   return this.mode()==='picture'?book.hasIllustrated===true:!!this.store.fullTexts()[book.id]?.pages.length;
 });
 minPage=computed(()=>this.detailStory()?.id==='tawanda-story'&&!this.readerFull()?2:1);
 maxPage=computed(()=>{
   const book=this.detailStory();
   if(!book)return this.minPage();
   if(this.readerFull()){
     return this.mode()==='picture'?(book.pageCount??1):(this.store.fullTexts()[book.id]?.pages.length??1);
   }
   return this.minPage()+Math.max(0,(BOOK_TEXTS[book.id]?.pages.length??1)-1);
 });
 readerPage=computed(()=>Math.max(this.minPage(),Math.min(this.maxPage(),this.store.page())));
 constructor(){
   this.router.events.pipe(takeUntilDestroyed()).subscribe(event=>{
     if(event instanceof NavigationEnd){
       const previousSection=this.section();
       this.url.set(event.urlAfterRedirects);
       if(this.section()!==previousSection){this.store.query.set('');this.themeFilter.set('');}
       window.scrollTo(0,0);
     }
   });
 }
 setMode(mode:'picture'|'text'){
   const book=this.detailStory();
   if(!book||mode===this.mode())return;
   void this.router.navigate(['/read',book.slug,...(mode==='text'?['text']:[])],{queryParamsHandling:'preserve'});
 }
 move(delta:number){this.store.turn(Math.max(this.minPage(),Math.min(this.maxPage(),this.readerPage()+delta)));}
 textPage():TextPage|null{
   const book=this.detailStory();
   if(!book)return null;
   const edition=this.readerFull()?this.store.fullTexts()[book.id]:BOOK_TEXTS[book.id];
   return edition?.pages[this.readerPage()-this.minPage()]??null;
 }
 search(e:Event){this.store.query.set((e.target as HTMLInputElement).value);}
 @HostListener('window:keydown',['$event']) key(event:KeyboardEvent){
   if(this.section()!=='read'||!this.detailStory()||(event.target instanceof HTMLElement&&event.target.matches('input,button,textarea,a')))return;
   if(event.key==='ArrowRight')this.move(1);
   if(event.key==='ArrowLeft')this.move(-1);
 }
}
@Component({selector:'app-account',standalone:true,imports:[RouterLink],templateUrl:'./account.html',styleUrl:'./account.css'})
class Account {
  api=inject(TinoApi);router=inject(Router);route=inject(ActivatedRoute);
  setupToken=new URLSearchParams(this.route.snapshot.fragment||'').get('setup')||'';
  mode=signal<'login'|'register'|'setup'>(this.setupToken?'setup':'login');email=signal('');password=signal('');busy=signal(false);error=signal('');
  constructor(){if(this.setupToken)history.replaceState(history.state,'',location.pathname+location.search);}
  setEmail(e:Event){this.email.set((e.target as HTMLInputElement).value);this.error.set('');}
  setPassword(e:Event){this.password.set((e.target as HTMLInputElement).value);this.error.set('');}
  switchMode(){this.mode.update(value=>value==='login'?'register':'login');this.error.set('');}
  async submit(e:Event){e.preventDefault();if(this.busy())return;this.busy.set(true);this.error.set('');try{if(this.mode()==='setup'){await this.api.setInitialPassword(this.email().trim(),this.password(),this.setupToken);this.setupToken='';this.mode.set('login');}else if(this.mode()==='login')await this.api.login(this.email().trim(),this.password());else await this.api.register(this.email().trim(),this.password());this.password.set('');await this.router.navigateByUrl('/library');}catch(error){this.error.set(error instanceof Error?error.message:'Account request failed. Please try again.');}finally{this.busy.set(false);}}
  async signOut(){if(this.busy())return;this.busy.set(true);try{await this.api.logout();await this.router.navigateByUrl('/');}catch(error){this.error.set(error instanceof Error?error.message:'Sign out failed. Please try again.');}finally{this.busy.set(false);}}
}
@Component({selector:'app-root',standalone:true,imports:[RouterLink,RouterOutlet],template:`
<a class="skip" href="#main">Skip to content</a>
<header><a class="brand" routerLink="/" aria-label="UbuntuStories home"><span class="brand-icon" aria-hidden="true">&#10022;</span><span class="brand-name"><span>Ubuntu</span><span class="brand-bottom">Stories</span></span></a>
<nav aria-label="Main navigation"><a routerLink="/explore" [class.active]="['explore','story','read'].includes(section())">Books</a><a routerLink="/audio" [class.active]="section()==='audio'">Listen</a><a routerLink="/animation" [class.active]="section()==='animation'">Watch</a><a routerLink="/learning" [class.active]="section()==='learning'">Learning</a></nav>
<div class="header-actions"><a class="subscribe-link" routerLink="/membership">Membership</a><a class="library-link" routerLink="/library">My Library <b>{{store.accessibleCount()}}</b></a><a routerLink="/account">Account</a><a class="cart-link" routerLink="/cart" [attr.aria-label]="'Cart, '+store.cart().length+' books'">Cart <b>{{store.cart().length}}</b></a></div></header>
<main id="main"><router-outlet/></main>
<footer><a class="footer-brand" routerLink="/">UbuntuStories</a><p>Where African Stories Come Alive</p><span>Zimbabwe first &middot; African stories for curious young readers</span></footer>
@if(store.notice()){<div class="toast" role="status">{{store.notice()}}<button (click)="store.notice.set('')" aria-label="Dismiss notification">x</button></div>}
`})
class App {doc=inject(DOCUMENT);store=inject(Stories);api=inject(TinoApi);router=inject(Router);path=signal(this.router.url);section=computed(()=>this.path().split(/[/?#]/)[1]);constructor(){void this.api.checkSession();this.router.events.pipe(takeUntilDestroyed()).subscribe(e=>{if(e instanceof NavigationEnd){this.path.set(e.urlAfterRedirects);updateSearchMetadata(this.doc,e.urlAfterRedirects);}});}}
bootstrapApplication(App,{providers:[provideRouter([{path:'',component:Experience},{path:'explore',component:Experience},{path:'library',component:Experience},{path:'cart',component:Experience},{path:'membership',component:Experience},{path:'account',component:Account},{path:'story/:slug',component:Experience},{path:'read/:slug/:format',component:Experience},{path:'read/:slug',component:Experience},{path:'audio/:slug',component:Audio},{path:'audio',component:Audio},{path:'animation',component:Animation},{path:'learning',component:Experience},{path:'**',redirectTo:''}]),provideServiceWorker('ngsw-worker.js',{enabled:!isDevMode(),registrationStrategy:'registerWhenStable:30000'})]}).catch(console.error);



