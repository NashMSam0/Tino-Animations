import {Audio} from './audio.js';
import {Animation} from './animation.js';
import {BOOK_TEXTS, TextBook, TextPage} from './book-text.generated.js';
import {StoryBackdrop} from './story-backdrop.js';
import {TinoApi} from './api.js';
import { bootstrapApplication } from '@angular/platform-browser';
import { Component, Injectable, signal, computed, inject, isDevMode, HostListener, effect } from '@angular/core';
import { provideRouter, Router, RouterLink, RouterOutlet, NavigationEnd, ActivatedRoute } from '@angular/router';
import { provideServiceWorker } from '@angular/service-worker';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

interface Story { id:string; title:string; slug:string; synopsis:string; theme:string; tag:string; sample:boolean; pageCount?:number; contentReady?:boolean; }
 const providedStories:Story[] = [
 {id:'tawanda-story',slug:'if-only-i-had-known',title:'The Last Ordinary Moment',synopsis:'A journey back home. A family finding its way to forgiveness. And a reminder that the stories we inherit can change the lives we build.',theme:'earth',tag:'Family & belonging',sample:false,pageCount:20,contentReady:true},
 {id:'debt-ocean',slug:'the-debt-deeper-than-an-ocean',title:'The Debt Deeper Than an Ocean',synopsis:'A 17-page illustrated story about Tawanda, a boy who learns that gratitude is a way of life. A story of honouring parents, kindness, honesty and the quiet sacrifices that carry a family forward.',theme:'ocean',tag:'Gratitude & family',sample:false,pageCount:17,contentReady:true},
 {id:'gold-diamonds',slug:'in-search-of-gold-we-lost-diamonds',title:'In Search of Gold, We Lost Diamonds',synopsis:'A peaceful village leaves home in pursuit of gold, only to discover that wealth can cost time with family, friendships, peace and the simple blessings that made life happy.',theme:'gold',tag:'Page 1 supplied',sample:false,pageCount:1,contentReady:false}
];
@Injectable({providedIn:'root'}) class Stories {
 api=inject(TinoApi); all=signal<Story[]>([providedStories[2]]); status=signal('Loading the published catalogue.'); query=signal(''); saved=signal<string[]>(this.load('tino.saved',[])); cart=signal<string[]>(this.load('tino.cart',[])); entitlements=signal<string[]>([]); fullTexts=signal<Record<string,TextBook>>({}); page=signal<number>(this.load('tino.page',2)); notice=signal('');
 constructor(){effect(()=>{const user=this.api.user();if(!user){this.entitlements.set([]);this.fullTexts.set({});return;}this.fullTexts.set({});void this.loadEntitlements(user.id);});void this.refresh();}
 load<T>(key:string,fallback:T):T {try{const value=JSON.parse(localStorage.getItem(key)||'null');if(key==='tino.saved'||key==='tino.cart')return (Array.isArray(value)&&value.every(item=>typeof item==='string')?value:fallback) as T;return (Number.isInteger(value)&&value>=1&&value<=21?value:fallback) as T;}catch{return fallback;}}
 persist(key:string,value:unknown){try{localStorage.setItem(key,JSON.stringify(value));}catch{this.notice.set('Browser storage is unavailable. Your changes will last for this visit.');}}
 async refresh(){this.status.set('Loading the published catalogue.');try{const response=await this.api.stories();const available=response.items.flatMap(item=>{const supplied=providedStories.find(book=>book.slug===item.slug);return supplied?[{...supplied,title:item.title,synopsis:item.synopsis,contentReady:item.isForSale}]:[];});this.all.set(available);this.status.set(available.length?'Published books from the library catalogue':'The library catalogue has no published books yet.');const user=this.api.user();if(user)void this.loadEntitlements(user.id);}catch{this.all.set(providedStories);this.status.set('The catalogue is unavailable. Please try again later.');}}
 async loadEntitlements(userId:string){const slugs=this.all().filter(book=>book.contentReady===true).map(book=>book.slug);const results=await Promise.all(slugs.map(async slug=>{try{return await this.api.entitlement(slug);}catch{return null;}}));if(this.api.user()?.id!==userId)return;const entitled=results.filter(result=>result?.hasAccess).map(result=>result!.slug);this.entitlements.set(entitled.map(slug=>providedStories.find(book=>book.slug===slug)?.id).filter((id):id is string=>!!id));const texts=await Promise.all(entitled.map(async slug=>{try{return [slug,await this.api.fullText(slug)] as const;}catch{return null;}}));if(this.api.user()?.id!==userId)return;const mapped:Record<string,TextBook>={};for(const entry of texts){if(!entry)continue;const book=providedStories.find(item=>item.slug===entry[0]);if(book)mapped[book.id]=entry[1];}this.fullTexts.set(mapped);}
 toggle(id:string){this.saved.update(items=>items.includes(id)?items.filter(value=>value!==id):[...items,id]);this.persist('tino.saved',this.saved());}
 addToCart(id:string){const book=this.all().find(item=>item.id===id);if(!book||book.contentReady===false||this.hasAccess(id)){this.notice.set('This title is not available for purchase yet.');return;}if(!this.cart().includes(id)){this.cart.update(items=>[...items,id]);this.persist('tino.cart',this.cart());}}
 removeFromCart(id:string){this.cart.update(items=>items.filter(item=>item!==id));this.persist('tino.cart',this.cart());}
 hasAccess(id:string){return this.entitlements().includes(id);}
 accessibleCount(){return this.all().filter(book=>this.hasAccess(book.id)).length;}
 coverImage(id:string){if(id==='tawanda-story')return '/covers/the-last-ordinary-moment.jpeg';if(id==='debt-ocean')return '/books/debt-deeper-than-ocean/cover.jpg';if(id==='gold-diamonds')return '/covers/in-search-of-gold.svg';return '';}
 hasText(id:string){return !!BOOK_TEXTS[id];}
 hasAudio(id:string){return !!BOOK_TEXTS[id];}
 hasPictures(id:string){return id==='tawanda-story'||id==='debt-ocean';}
 canReadPictures(id:string){return this.hasPictures(id);}
 textBook(id:string):TextBook|null{return this.fullTexts()[id]??BOOK_TEXTS[id]??null;}
 textPage(id:string,page:number):TextPage|null{const book=this.textBook(id);if(!book)return null;const index=this.hasAccess(id)?page-1:id==='tawanda-story'?page-2:page-1;return book.pages[index]??null;}
 pageCount(id:string){return this.all().find(item=>item.id===id)?.pageCount||20;}
 debtPageUrl(page:number){const n=String(page).padStart(2,'0');return page<=2?'/books/debt-deeper-than-ocean/pages/page-'+n+'.jpeg':this.api.apiBase+'/media/the-debt-deeper-than-an-ocean/pages/'+page;}
 bookPageUrl(page:number){return this.api.apiBase+'/media/if-only-i-had-known/pages/'+page;}
 turn(page:number){const safe=Math.max(1,Math.min(20,page));this.page.set(safe);this.persist('tino.page',safe);}
}
@Component({selector:'app-experience',standalone:true,imports:[RouterLink,StoryBackdrop],templateUrl:'./experience.html'})
class Experience {
 store=inject(Stories);router=inject(Router);url=signal(this.router.url.split('?')[0]);mode=signal<'picture'|'text'>('picture');font=signal(21);
 section=computed(()=>this.url().split('/')[1]||'home');
 selected=computed(()=>this.store.all().find(s=>s.slug===this.url().split('/')[2])||providedStories[0]);
 filtered=computed(()=>this.store.all().filter(s=>(this.section()!=='library'||this.store.hasAccess(s.id))&&[s.title,s.synopsis,s.tag].join(' ').toLowerCase().includes(this.store.query().toLowerCase())));
 cartItems=computed(()=>this.store.cart().map(id=>this.store.all().find(s=>s.id===id)).filter((s):s is Story=>!!s));
 libraryItems=computed(()=>this.store.all().filter(s=>this.store.hasAccess(s.id)));
 constructor(){this.syncMode();this.router.events.pipe(takeUntilDestroyed()).subscribe(e=>{if(e instanceof NavigationEnd){this.url.set(e.urlAfterRedirects.split('?')[0]);this.store.query.set('');this.syncMode();window.scrollTo(0,0);if(this.section()==='read')this.clampPage();}});}
 syncMode(){const requested=this.url().split('/')[3]==='text'?'text':'picture';this.mode.set(requested==='picture'&&this.store.canReadPictures(this.selected().id)?'picture':'text');}
 setMode(mode:'picture'|'text'){this.router.navigate(['/read',this.selected().slug,...(mode==='text'?['text']:[])]);}
 move(delta:number){this.store.turn(Math.max(this.minPage(),Math.min(this.maxPage(),this.store.page()+delta)));}
 minPage(){return this.selected().id==='tawanda-story'&&!this.store.hasAccess(this.selected().id)?2:1;}
 maxPage(){const id=this.selected().id;if(id==='debt-ocean')return this.store.hasAccess(id)?17:2;if(id==='gold-diamonds')return 1;if(id==='tawanda-story')return this.store.hasAccess(id)?20:3;return 21;}
 previewNumber(){return this.selected().id==='tawanda-story'?this.store.page()-1:this.store.page();}
 textPage():TextPage|null{return this.store.textPage(this.selected().id,this.store.page());}
 goldNote(){return 'This is the supplied first page. The rest of the book has not been added yet.';}
 clampPage(){const min=this.minPage();const max=this.maxPage();if(this.store.page()<min||this.store.page()>max)this.store.turn(Math.min(max,Math.max(min,this.store.page())));}
 search(e:Event){this.store.query.set((e.target as HTMLInputElement).value);}
 @HostListener('window:keydown',['$event']) key(e:KeyboardEvent){if(this.section()!=='read'||(e.target as HTMLElement).matches('input,button,textarea'))return;const min=this.minPage();const max=this.maxPage();if(e.key==='ArrowRight')this.store.turn(Math.min(max,Math.max(min,this.store.page())+1));if(e.key==='ArrowLeft')this.store.turn(Math.max(min,Math.max(min,this.store.page())-1));}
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
<nav aria-label="Main navigation"><a routerLink="/" [class.active]="path()==='/'">Discover</a><a routerLink="/explore" [class.active]="path()==='/explore'">Books</a><a routerLink="/membership" [class.active]="path()==='/membership'">Membership</a><a routerLink="/audio" [class.active]="path()==='/audio'">Audio</a><a routerLink="/animation" [class.active]="path()==='/animation'">Animation</a><a routerLink="/learning" [class.active]="path()==='/learning'">Learning</a><a routerLink="/account" [class.active]="path()==='/account'">{{api.user()?.email||'Account'}}</a></nav>
<div class="header-actions"><a class="subscribe-link" routerLink="/membership">Membership</a><a class="cart-link" routerLink="/cart" [attr.aria-label]="'Cart, '+store.cart().length+' books'">Cart <b>{{store.cart().length}}</b></a><a class="library-link" routerLink="/library">My library <b>{{store.accessibleCount()}}</b></a></div></header>
<main id="main"><router-outlet/></main>
<footer><a class="footer-brand" routerLink="/">UbuntuStories</a><p>Where African Stories Come Alive</p><span>Zimbabwe first &middot; African stories for curious young readers</span></footer>
@if(store.notice()){<div class="toast" role="status">{{store.notice()}}<button (click)="store.notice.set('')" aria-label="Dismiss notification">x</button></div>}
`})
class App {store=inject(Stories);api=inject(TinoApi);router=inject(Router);path=signal(this.router.url);constructor(){void this.api.checkSession();this.router.events.pipe(takeUntilDestroyed()).subscribe(e=>{if(e instanceof NavigationEnd)this.path.set(e.urlAfterRedirects);});}}
bootstrapApplication(App,{providers:[provideRouter([{path:'',component:Experience},{path:'explore',component:Experience},{path:'library',component:Experience},{path:'cart',component:Experience},{path:'membership',component:Experience},{path:'account',component:Account},{path:'story/:slug',component:Experience},{path:'read/:slug/:format',component:Experience},{path:'read/:slug',component:Experience},{path:'audio/:slug',component:Audio},{path:'audio',component:Audio},{path:'animation',component:Animation},{path:'learning',component:Experience},{path:'**',redirectTo:''}]),provideServiceWorker('ngsw-worker.js',{enabled:!isDevMode(),registrationStrategy:'registerWhenStable:30000'})]}).catch(console.error);



