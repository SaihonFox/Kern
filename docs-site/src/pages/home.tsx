import { motion } from "motion/react";
import {
	ArrowRight,
	Boxes,
	Braces,
	ChevronRight,
	Cpu,
	Files,
	Gauge,
	GitBranch,
	Layers,
	Library,
	Play,
	ShieldCheck,
	Sparkles,
	Terminal,
	Wand2,
	Zap,
} from "lucide-react";
import { useState } from "react";
import { Aurora } from "../components/motion/aurora";
import { CountUp } from "../components/motion/count-up";
import { Reveal, Stagger, StaggerItem } from "../components/motion/reveal";
import { SpotlightCard } from "../components/motion/spotlight-card";
import { ButtonLink } from "../components/ui/button-link";
import { Badge } from "../components/ui/badge";
import { Card } from "../components/ui/card";
import { CodeBlock } from "../components/ui/code-block";
import { Kbd } from "../components/ui/kbd";
import { Progress } from "../components/ui/progress";
import { SegmentedControl } from "../components/ui/segmented-control";
import { Tabs } from "../components/ui/tabs";
import { TypingCode } from "../components/motion/typing-code";

const heroCode = `unit Point(f64 x, f64 y) {
	f64 len => ($x ** 2 + $y ** 2) ** 0.5
	op +(Point other) -> Point
		Point($x + other.x, $y + other.y)
}

fun main {
	Point a(3.0, 4.0)
	println(f"len = \${a.len:.2f}")
}`;

const features = [
	{
		icon: ShieldCheck,
		title: "Statically typed",
		text: "Types are checked before a single instruction runs. Unions, units, generics and smart casts are first-class.",
	},
	{
		icon: Braces,
		title: "Expression-oriented",
		text: "Blocks, if, match and loop produce values. Code reads top to bottom; controls flow explicitly.",
	},
	{
		icon: Cpu,
		title: "Compact bytecode",
		text: "A stack-based .kbc format, a small VM and a stable linker. Libraries match types by full name.",
	},
	{
		icon: Layers,
		title: "Four targets",
		text: "Run on the VM, publish NativeAOT, ship WebAssembly, or transpile to C# and Kotlin.",
	},
	{
		icon: Wand2,
		title: "Tools included",
		text: "CLI, formatter, REPL, test runner, profiler, LSP and a DAP debugger with attach support.",
	},
	{
		icon: Library,
		title: "Batteries included",
		text: "36 modules cover math, crypto, HTTP, databases, JSON, YAML, TOML, regex and the web.",
	},
];

const pipeline = ["Lexer", "Parser", "AST", "Binder", "Codegen", "Bytecode", "VM"];

const marquee = [
	"bytes → AST → bytecode",
	"snake_case everywhere",
	"value semantics",
	"panics, not exceptions",
	"websocket ready",
	"native aot",
	"wasm target",
	"1,172 tests green",
	"spec first",
	"deterministic builds",
];

function HeroTerminal() {
	return (
		<div className="relative">
			<div className="absolute -inset-4 -z-10 rounded-3xl bg-[radial-gradient(ellipse_at_center,var(--glow),transparent_70%)] blur-2xl" />
			<motion.div
				initial={{ opacity: 0, y: 26, rotate: -1 }}
				animate={{ opacity: 1, y: 0, rotate: 0 }}
				transition={{ duration: 0.7, delay: 0.15, ease: [0.2, 0.7, 0.2, 1] }}
				className="overflow-hidden rounded-2xl border border-line bg-code-bg shadow-[0_50px_120px_-40px_rgba(0,0,0,0.9)]"
			>
				<div className="flex items-center gap-2 border-b border-white/[0.07] px-4 py-2.5">
					<span className="size-2.5 rounded-full bg-[#ff5f57]" />
					<span className="size-2.5 rounded-full bg-[#febc2e]" />
					<span className="size-2.5 rounded-full bg-[#28c840]" />
					<span className="ml-2 font-mono text-[11px] text-white/40">kern — hello.kern</span>
					<Badge size="sm" className="ml-auto border-white/10 bg-white/5 text-[9px] text-white/50">
						VM
					</Badge>
				</div>
				<div className="p-5 font-mono text-[12.5px] leading-6 text-white/80">
					<TypingCode
						speed={22}
						lines={["$ kernc run hello.kern", "hello, world!", "", "$ kernc test", "✓ 42 tests passed in 0.18s"]}
					/>
				</div>
				<div className="flex items-center justify-between border-t border-white/[0.07] px-4 py-2 font-mono text-[10px] text-white/35">
					<span className="flex items-center gap-1.5">
						<span className="size-1.5 animate-pulse rounded-full bg-brand" /> ready
					</span>
					<span>kernc 0.1.0</span>
				</div>
			</motion.div>

			<motion.div
				initial={{ opacity: 0, scale: 0.9 }}
				animate={{ opacity: 1, scale: 1 }}
				transition={{ delay: 0.9, duration: 0.5 }}
				className="absolute -bottom-7 -left-5 hidden items-center gap-2 rounded-xl border border-line bg-canvas-elevated px-3 py-2 shadow-xl sm:flex"
			>
				<span className="inline-flex size-7 items-center justify-center rounded-lg bg-brand-soft text-brand">
					<Zap className="size-3.5" />
				</span>
				<div>
					<p className="text-[10px] uppercase tracking-wider text-muted">Bytecode</p>
					<p className="font-mono text-[11px] text-ink">8.4 KB · load &lt; 1 ms</p>
				</div>
			</motion.div>

			<motion.div
				initial={{ opacity: 0, scale: 0.9 }}
				animate={{ opacity: 1, scale: 1 }}
				transition={{ delay: 1.15, duration: 0.5 }}
				className="absolute -right-4 -top-5 hidden items-center gap-2 rounded-xl border border-line bg-canvas-elevated px-3 py-2 shadow-xl md:flex"
			>
				<Badge variant="brand" dot>
					tests green
				</Badge>
				<span className="font-mono text-[11px] text-muted">1172/1172</span>
			</motion.div>
		</div>
	);
}

function ShowcaseCard() {
	const [tab, setTab] = useState("domains");
	const [view, setView] = useState("list");
	return (
		<div className="grid gap-4 md:grid-cols-3">
			<Card className="md:col-span-2" padding="none">
				<div className="border-b border-line p-4">
					<Tabs
						value={tab}
						onChange={setTab}
						items={[
							{ id: "domains", label: "Domains" },
							{ id: "targets", label: "Targets" },
							{ id: "tests", label: "Tests" },
						]}
					/>
				</div>
				<div className="p-5">
					{tab === "domains" && (
						<div className="space-y-3">
							{[
								["kern.num", "matrices, eigen, FFT", 92],
								["kern.security", "BLAKE3, Ed25519, Argon2id", 78],
								["kern.http", "routing, SSE, websockets", 66],
							].map(([name, text, value]) => (
								<div key={name as string}>
									<div className="mb-1 flex items-baseline justify-between">
										<span className="font-mono text-xs text-ink">{name}</span>
										<span className="text-[10px] text-muted">{text}</span>
									</div>
									<Progress value={value as number} size="sm" />
								</div>
							))}
						</div>
					)}
					{tab === "targets" && (
						<div className="flex flex-wrap gap-2">
							{["Kern VM", "WebAssembly", "NativeAOT", "C#", "Kotlin"].map((target) => (
								<Badge key={target} variant="outline">
									{target}
								</Badge>
							))}
							<p className="mt-3 text-xs leading-relaxed text-muted">
								One program, several runtimes. Native publication picks AOT when the program allows it and explains the
								fallback when it does not.
							</p>
						</div>
					)}
					{tab === "tests" && (
						<div className="space-y-2 font-mono text-[11px]">
							{["lexer 214", "parser 302", "binder 388", "runtime 267"].map((row) => (
								<div key={row} className="flex items-center gap-2 text-muted">
									<span className="text-brand">✓</span> {row}
								</div>
							))}
						</div>
					)}
				</div>
			</Card>
			<Card padding="none">
				<div className="flex items-center justify-between border-b border-line px-3 py-2">
					<span className="text-[11px] font-medium text-muted">View</span>
					<SegmentedControl
						size="sm"
						value={view}
						onChange={setView}
						options={[
							{ value: "list", label: "List" },
							{ value: "grid", label: "Grid" },
						]}
					/>
				</div>
				<div className={view === "list" ? "space-y-2 p-3" : "grid grid-cols-2 gap-2 p-3"}>
					{["Button", "Toast", "Tabs", "Dialog"].map((name) => (
						<div key={name} className="rounded-lg border border-line bg-surface-2/50 px-2.5 py-2">
							<p className="text-[11px] text-ink">{name}</p>
							<p className="text-[9px] text-muted">ready</p>
						</div>
					))}
				</div>
			</Card>
		</div>
	);
}

export function HomePage() {
	return (
		<div>
			<section className="relative overflow-hidden">
				<Aurora className="h-[680px]" />
				<div className="absolute inset-0 grid-bg opacity-70" />
				<div className="container-page relative pb-24 pt-16 sm:pt-24">
					<div className="grid items-center gap-14 lg:grid-cols-[1.05fr_1fr]">
						<div>
							<motion.div
								initial={{ opacity: 0, y: 12 }}
								animate={{ opacity: 1, y: 0 }}
								transition={{ duration: 0.5 }}
								className="inline-flex items-center gap-2 rounded-full border border-line bg-surface/70 py-1 pl-1 pr-3 text-[11px] backdrop-blur"
							>
								<span className="rounded-full bg-brand px-2 py-0.5 text-[10px] font-semibold text-brand-ink">v0.1</span>
								<span className="text-muted">WebAssembly, parser combinators, typed reflection</span>
								<ChevronRight className="size-3 text-muted" />
							</motion.div>

							<motion.h1
								initial={{ opacity: 0, y: 16 }}
								animate={{ opacity: 1, y: 0 }}
								transition={{ duration: 0.6, delay: 0.06 }}
								className="mt-5 text-balance text-[2.6rem] font-semibold leading-[1.05] tracking-[-0.035em] text-ink sm:text-6xl"
							>
								A language that <span className="text-gradient">fits in your head</span>.
							</motion.h1>

							<motion.p
								initial={{ opacity: 0, y: 16 }}
								animate={{ opacity: 1, y: 0 }}
								transition={{ duration: 0.6, delay: 0.12 }}
								className="mt-5 max-w-xl text-[15px] leading-relaxed text-ink-soft sm:text-base"
							>
								Kern is statically typed and expression-oriented: units, pattern matching, async tasks and a compact
								bytecode VM — specified, tested and built in the open.
							</motion.p>

							<motion.div
								initial={{ opacity: 0, y: 16 }}
								animate={{ opacity: 1, y: 0 }}
								transition={{ duration: 0.6, delay: 0.18 }}
								className="mt-7 flex flex-wrap items-center gap-3"
							>
								<ButtonLink to="/docs/quickstart" size="lg" trailing={<ArrowRight className="size-4" />}>
									Start building
								</ButtonLink>
								<ButtonLink to="/components" size="lg" variant="outline" leading={<Boxes className="size-4" />}>
									Component gallery
								</ButtonLink>
								<span className="flex items-center gap-1.5 text-[11px] text-muted">
									<Kbd>⌘</Kbd>
									<Kbd>K</Kbd>
									search
								</span>
							</motion.div>

							<motion.div
								initial={{ opacity: 0 }}
								animate={{ opacity: 1 }}
								transition={{ delay: 0.4 }}
								className="mt-10 grid max-w-lg grid-cols-2 gap-x-8 gap-y-5 sm:grid-cols-4"
							>
								{[
									{ value: <CountUp to={1172} />, label: "tests green" },
									{ value: <CountUp to={36} />, label: "stdlib modules" },
									{ value: <CountUp to={1667} />, label: "signatures" },
									{ value: <CountUp to={4} />, label: "targets" },
								].map((stat) => (
									<div key={stat.label}>
										<p className="text-xl font-semibold tracking-tight text-ink">{stat.value}</p>
										<p className="text-[11px] text-muted">{stat.label}</p>
									</div>
								))}
							</motion.div>
						</div>

						<HeroTerminal />
					</div>
				</div>
			</section>

			<section className="border-y border-line bg-surface/40 py-3">
				<div className="relative flex overflow-hidden fade-mask-x">
					<div className="flex w-max animate-marquee items-center gap-8 pr-8">
						{[...marquee, ...marquee].map((item, index) => (
							<span key={`${item}-${index}`} className="flex items-center gap-8 whitespace-nowrap font-mono text-[11px] uppercase tracking-wider text-muted">
								{item}
								<span className="size-1 rounded-full bg-brand/60" />
							</span>
						))}
					</div>
				</div>
			</section>

			<section className="container-page py-20 sm:py-24">
				<Reveal>
					<p className="text-[11px] font-semibold uppercase tracking-[0.16em] text-brand">Why Kern</p>
					<h2 className="mt-2 max-w-xl text-balance text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
						Small language, serious tooling.
					</h2>
					<p className="mt-3 max-w-2xl text-[15px] leading-relaxed text-muted">
						Everything lives in one repository: the compiler, the VM, the standard library, the debugger and the
						editor integration. One design, tested end to end.
					</p>
				</Reveal>

				<Stagger className="mt-10 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
					{features.map((feature) => (
						<StaggerItem key={feature.title}>
							<SpotlightCard className="h-full rounded-2xl border border-line bg-surface p-5 transition-all duration-300 hover:-translate-y-0.5 hover:border-line-strong">
								<span className="inline-flex size-9 items-center justify-center rounded-xl border border-line bg-surface-2 text-brand">
									<feature.icon className="size-4" />
								</span>
								<h3 className="mt-4 text-sm font-semibold text-ink">{feature.title}</h3>
								<p className="mt-1.5 text-[13px] leading-relaxed text-muted">{feature.text}</p>
							</SpotlightCard>
						</StaggerItem>
					))}
				</Stagger>
			</section>

			<section className="border-y border-line bg-surface/30">
				<div className="container-page py-20">
					<div className="grid items-start gap-12 lg:grid-cols-2">
						<Reveal>
							<p className="text-[11px] font-semibold uppercase tracking-[0.16em] text-brand">Pipeline</p>
							<h2 className="mt-2 text-3xl font-semibold tracking-tight text-ink">From source to bytecode, without magic.</h2>
							<p className="mt-3 text-[15px] leading-relaxed text-muted">
								Every stage is a separate, testable component. The same bound tree feeds the VM, the transpiler and the
								API reference generator.
							</p>
							<div className="mt-7 flex flex-wrap items-center gap-1.5">
								{pipeline.map((stage, index) => (
									<span key={stage} className="flex items-center gap-1.5">
										<span className="rounded-lg border border-line bg-canvas px-2.5 py-1.5 font-mono text-[11px] text-ink-soft transition-colors hover:border-brand/50 hover:text-ink">
											{stage}
										</span>
										{index < pipeline.length - 1 && <ChevronRight className="size-3.5 text-muted/60" />}
									</span>
								))}
							</div>
							<ul className="mt-7 space-y-3 text-[13px] text-ink-soft">
								<li className="flex items-start gap-2.5">
									<Files className="mt-0.5 size-4 shrink-0 text-brand" />
									<span>Sources compile to <code className="font-mono text-xs text-ink">.kbc</code> once and link by full type name.</span>
								</li>
								<li className="flex items-start gap-2.5">
									<GitBranch className="mt-0.5 size-4 shrink-0 text-brand" />
									<span>Requested bytecode stays browsable: modules, functions and locals are all in the file.</span>
								</li>
								<li className="flex items-start gap-2.5">
									<Gauge className="mt-0.5 size-4 shrink-0 text-brand" />
									<span>Optimisations at -O1/-O2 fold eligible calls; debug and profiling sessions keep them intact.</span>
								</li>
							</ul>
						</Reveal>
						<Reveal delay={0.1}>
							<CodeBlock code={heroCode} filename="point.kern" maxHeight={380} />
						</Reveal>
					</div>
				</div>
			</section>

			<section className="container-page py-20 sm:py-24">
				<Reveal className="flex flex-wrap items-end justify-between gap-4">
					<div>
						<p className="text-[11px] font-semibold uppercase tracking-[0.16em] text-brand">Gallery</p>
						<h2 className="mt-2 text-3xl font-semibold tracking-tight text-ink sm:text-4xl">Built in public, one component at a time.</h2>
						<p className="mt-3 max-w-2xl text-[15px] leading-relaxed text-muted">
							This site is its own dogfood: tokens, motion and layout are documented live. Open any component for
							variants, code and props.
						</p>
					</div>
					<ButtonLink to="/components" variant="outline" trailing={<ArrowRight className="size-4" />}>
						All components
					</ButtonLink>
				</Reveal>
				<div className="mt-8">
					<ShowcaseCard />
				</div>
			</section>

			<section className="container-page pb-24">
				<Reveal>
					<div className="spotlight-border relative overflow-hidden rounded-3xl border border-line bg-surface px-6 py-12 text-center sm:px-12">
						<Aurora intensity="sm" />
						<div className="relative">
							<Badge variant="brand" dot>
								Open source · MIT
							</Badge>
							<h2 className="mx-auto mt-4 max-w-xl text-balance text-3xl font-semibold tracking-tight text-ink">
								Read the spec, run the tests, ship something.
							</h2>
							<p className="mx-auto mt-3 max-w-lg text-[14px] leading-relaxed text-muted">
								Kern is built from a single specification with a green test suite. Start with the quick start, then
								explore the language and the standard library.
							</p>
							<div className="mt-6 flex flex-wrap items-center justify-center gap-3">
								<ButtonLink to="/docs/quickstart" size="lg" leading={<Play className="size-4" />}>
									Quick start
								</ButtonLink>
								<ButtonLink to="/docs" size="lg" variant="secondary" leading={<Terminal className="size-4" />}>
									Documentation
								</ButtonLink>
							</div>
							<div className="mt-6 flex flex-wrap items-center justify-center gap-2 text-[11px] text-muted">
								<Sparkles className="size-3.5 text-brand" />
								<span>No runtime dependencies · deterministic builds · spec-first</span>
							</div>
						</div>
					</div>
				</Reveal>
			</section>
		</div>
	);
}
