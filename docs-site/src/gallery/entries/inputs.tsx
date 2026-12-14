import { AtSign, CreditCard, Eye, EyeOff, Lock, Mail, Search } from "lucide-react";
import { useState } from "react";
import { Checkbox } from "../../components/ui/checkbox";
import { Input } from "../../components/ui/input";
import { RadioGroup } from "../../components/ui/radio-group";
import { Select } from "../../components/ui/select";
import { Slider } from "../../components/ui/slider";
import { Switch } from "../../components/ui/switch";
import { Textarea } from "../../components/ui/textarea";
import type { ComponentEntry } from "../types";

function InputBasicDemo() {
	return (
		<div className="w-full max-w-sm space-y-4">
			<Input label="Project name" placeholder="my-kern-app" hint="Lowercase letters, numbers and dashes." />
			<Input label="Email" type="email" placeholder="you@example.com" defaultValue="saihon@kern.dev" />
			<Input label="Disabled" placeholder="Not editable" disabled />
		</div>
	);
}

function InputIconsDemo() {
	const [show, setShow] = useState(false);
	return (
		<div className="w-full max-w-sm space-y-4">
			<Input leading={<AtSign className="size-4" />} placeholder="username" defaultValue="saihon" />
			<Input leading={<Mail className="size-4" />} placeholder="you@example.com" />
			<Input
				type={show ? "text" : "password"}
				leading={<Lock className="size-4" />}
				placeholder="Password"
				defaultValue="hunter2"
				trailing={
					<button type="button" onClick={() => setShow((value) => !value)} aria-label="Toggle password">
						{show ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
					</button>
				}
			/>
			<Input leading={<Search className="size-4" />} placeholder="Search documentation" inputSize="sm" />
		</div>
	);
}

function InputErrorDemo() {
	return (
		<div className="w-full max-w-sm space-y-4">
			<Input label="Work email" defaultValue="saihon@" error="Enter a valid email address." />
			<Input label="Card number" leading={<CreditCard className="size-4" />} placeholder="4242 4242 4242 4242" hint="We never store card details." />
		</div>
	);
}

function InputSizesDemo() {
	return (
		<div className="w-full max-w-sm space-y-4">
			<Input inputSize="sm" placeholder="Small input" />
			<Input inputSize="md" placeholder="Medium input" />
			<Input inputSize="lg" placeholder="Large input" />
		</div>
	);
}

function TextareaDemo() {
	const [text, setText] = useState("Kern is a small language with a fast bytecode VM.");
	return (
		<div className="w-full max-w-sm">
			<Textarea
				label="Project description"
				value={text}
				onChange={(event) => setText(event.target.value.slice(0, 160))}
				hint={`${text.length}/160 characters`}
				rows={4}
			/>
		</div>
	);
}

function TextareaErrorDemo() {
	return (
		<div className="w-full max-w-sm">
			<Textarea label="Release notes" placeholder="What changed?" rows={4} error="Release notes cannot be empty." />
		</div>
	);
}

function SelectDemo() {
	const [framework, setFramework] = useState("kern");
	const [size, setSize] = useState("md");
	return (
		<div className="w-full max-w-sm space-y-4">
			<Select
				label="Target runtime"
				value={framework}
				onChange={(event) => setFramework(event.target.value)}
				hint="Choose where the bytecode runs."
				options={[
					{ value: "kern", label: "Kern VM" },
					{ value: "wasm", label: "WebAssembly" },
					{ value: "native", label: "Native AOT" },
				]}
			/>
			<Select
				label="Size"
				value={size}
				onChange={(event) => setSize(event.target.value)}
				selectSize="sm"
				options={[
					{ value: "sm", label: "Small" },
					{ value: "md", label: "Medium" },
					{ value: "lg", label: "Large" },
				]}
			/>
		</div>
	);
}

function CheckboxDemo() {
	const [selected, setSelected] = useState<string[]>(["tests"]);
	const toggle = (value: string) =>
		setSelected((prev) => (prev.includes(value) ? prev.filter((item) => item !== value) : [...prev, value]));

	return (
		<div className="w-full max-w-sm space-y-3">
			<Checkbox
				label="Run tests"
				description="Execute the full xUnit suite after building."
				checked={selected.includes("tests")}
				onChange={() => toggle("tests")}
			/>
			<Checkbox
				label="Check style"
				description="Tabs, CRLF and file length limits."
				checked={selected.includes("style")}
				onChange={() => toggle("style")}
			/>
			<Checkbox label="Publish release" checked={selected.includes("release")} onChange={() => toggle("release")} />
			<Checkbox label="Disabled option" disabled />
			<p className="pt-2 font-mono text-[11px] text-muted">selected = [{selected.map((item) => `"${item}"`).join(", ")}]</p>
		</div>
	);
}

function CheckboxIndeterminateDemo() {
	const [all, setAll] = useState(false);
	const [some, setSome] = useState(true);
	const indeterminate = some && !all;
	return (
		<div className="w-full max-w-sm space-y-3">
			<Checkbox
				label="Everything"
				checked={all}
				indeterminate={indeterminate}
				onChange={(event) => {
					setAll(event.target.checked);
					setSome(event.target.checked);
				}}
			/>
			<div className="ml-8 space-y-2 border-l border-line pl-4">
				<Checkbox label="Sources" checked={some && !all} onChange={(event) => setSome(event.target.checked)} />
				<Checkbox label="Tests" checked={all} onChange={(event) => setAll(event.target.checked)} />
				<Checkbox label="Docs" checked={all} onChange={(event) => setAll(event.target.checked)} />
			</div>
		</div>
	);
}

function RadioDemo() {
	const [plan, setPlan] = useState("pro");
	return (
		<div className="w-full max-w-sm">
			<RadioGroup
				value={plan}
				onChange={setPlan}
				options={[
					{ value: "free", label: "Hobby", description: "For side projects and experiments." },
					{ value: "pro", label: "Pro", description: "Unlimited builds, private packages." },
					{ value: "team", label: "Team", description: "Shared cache and role-based access." },
				]}
			/>
		</div>
	);
}

function RadioHorizontalDemo() {
	const [value, setValue] = useState("m");
	return (
		<div className="w-full max-w-md">
			<RadioGroup
				orientation="horizontal"
				value={value}
				onChange={setValue}
				options={[
					{ value: "s", label: "S" },
					{ value: "m", label: "M" },
					{ value: "l", label: "L" },
					{ value: "xl", label: "XL" },
				]}
			/>
		</div>
	);
}

function SwitchDemo() {
	const [enabled, setEnabled] = useState({ build: true, tests: true, deploy: false });
	return (
		<div className="w-full max-w-sm space-y-4 rounded-xl border border-line bg-surface p-4">
			<Switch label="Build on push" description="Compile every branch." checked={enabled.build} onCheckedChange={(value) => setEnabled((prev) => ({ ...prev, build: value }))} />
			<Switch label="Run tests" description="Block merges on failures." checked={enabled.tests} onCheckedChange={(value) => setEnabled((prev) => ({ ...prev, tests: value }))} />
			<Switch label="Auto deploy" description="Ship tagged releases." checked={enabled.deploy} onCheckedChange={(value) => setEnabled((prev) => ({ ...prev, deploy: value }))} />
		</div>
	);
}

function SwitchSizesDemo() {
	const [small, setSmall] = useState(true);
	const [large, setLarge] = useState(true);
	return (
		<div className="flex flex-wrap items-center justify-center gap-6">
			<div className="flex items-center gap-3">
				<span className="text-xs text-muted">Small</span>
				<Switch size="sm" checked={small} onCheckedChange={setSmall} />
			</div>
			<div className="flex items-center gap-3">
				<span className="text-xs text-muted">Medium</span>
				<Switch checked={large} onCheckedChange={setLarge} />
			</div>
			<div className="flex items-center gap-3">
				<span className="text-xs text-muted">Disabled</span>
				<Switch checked={false} onCheckedChange={() => undefined} disabled />
			</div>
		</div>
	);
}

function SliderDemo() {
	const [volume, setVolume] = useState(64);
	const [budget, setBudget] = useState(40);
	return (
		<div className="w-full max-w-sm space-y-7">
			<Slider label="Volume" value={volume} onChange={setVolume} suffix="%" />
			<Slider label="Monthly budget" value={budget} onChange={setBudget} min={0} max={200} step={5} suffix=" USD" />
			<Slider label="Disabled" value={30} onChange={() => undefined} disabled />
		</div>
	);
}

function SliderMarksDemo() {
	const [value, setValue] = useState(2);
	const labels = ["XS", "S", "M", "L", "XL"];
	return (
		<div className="w-full max-w-sm">
			<Slider label="Density" value={value} onChange={setValue} min={0} max={4} />
			<div className="mt-2 flex justify-between font-mono text-[10px] text-muted">
				{labels.map((label, index) => (
					<span key={label} className={index === value ? "text-brand" : undefined}>
						{label}
					</span>
				))}
			</div>
		</div>
	);
}

export const inputEntries: ComponentEntry[] = [
	{
		slug: "input",
		name: "Input",
		description: "A single-line field with label, hint, error, icon slots and three sizes.",
		category: "Inputs",
		tags: ["form", "text", "field"],
		status: "stable",
		examples: [
			{
				id: "basic",
				title: "Labels and hints",
				description: "Hints are linked with `aria-describedby`; the error replaces the hint.",
				code: `<Input label="Project name" placeholder="my-kern-app"
	hint="Lowercase letters, numbers and dashes." />
<Input label="Email" type="email" defaultValue="you@example.com" />`,
				render: () => <InputBasicDemo />,
			},
			{
				id: "icons",
				title: "Icons and actions",
				description: "`leading` and `trailing` sit inside the field frame.",
				code: `<Input leading={<AtSign />} placeholder="username" />
<Input leading={<Lock />} type={show ? "text" : "password"}
	trailing={<button onClick={toggle}>{show ? <EyeOff /> : <Eye />}</button>} />`,
				render: () => <InputIconsDemo />,
			},
			{
				id: "error",
				title: "Validation",
				description: "Pass `error` to switch the border, ring and helper text to the danger tone.",
				code: `<Input label="Work email" defaultValue="saihon@"
	error="Enter a valid email address." />`,
				render: () => <InputErrorDemo />,
			},
			{
				id: "sizes",
				title: "Sizes",
				description: "`sm` is 32px, `md` is 40px and `lg` is 48px tall.",
				code: `<Input inputSize="sm" placeholder="Small" />
<Input inputSize="md" placeholder="Medium" />
<Input inputSize="lg" placeholder="Large" />`,
				render: () => <InputSizesDemo />,
			},
		],
		props: [
			{ name: "label", type: "string", description: "Visible label linked to the input id." },
			{ name: "hint", type: "string", description: "Helper text below the field." },
			{ name: "error", type: "string", description: "Error text; also sets aria-invalid." },
			{ name: "leading / trailing", type: "ReactNode", description: "Adornments inside the field." },
			{ name: "inputSize", type: '"sm" | "md" | "lg"', default: '"md"', description: "Field height and font size." },
		],
	},
	{
		slug: "textarea",
		name: "Textarea",
		description: "Multi-line text with the same label, hint and error API as Input.",
		category: "Inputs",
		tags: ["form", "text", "multiline"],
		examples: [
			{
				id: "basic",
				title: "With counter",
				description: "Limit the value in your change handler and show the remaining budget in the hint.",
				code: `<Textarea label="Project description" rows={4}
	value={text} onChange={update}
	hint={\`\${text.length}/160 characters\`} />`,
				render: () => <TextareaDemo />,
			},
			{
				id: "error",
				title: "Error state",
				description: "Errors keep the layout stable so the page does not jump.",
				code: `<Textarea label="Release notes" rows={4}
	error="Release notes cannot be empty." />`,
				render: () => <TextareaErrorDemo />,
			},
		],
		props: [
			{ name: "label", type: "string", description: "Field label." },
			{ name: "hint", type: "string", description: "Helper text." },
			{ name: "error", type: "string", description: "Error message." },
			{ name: "rows", type: "number", description: "Initial height in rows (native textarea prop)." },
		],
	},
	{
		slug: "select",
		name: "Select",
		description: "A styled native select: keyboard and mobile behaviour for free, custom visuals on top.",
		category: "Inputs",
		tags: ["form", "dropdown", "choice"],
		examples: [
			{
				id: "basic",
				title: "Native select",
				description: "Controlled or uncontrolled; options are plain data.",
				code: `<Select label="Target runtime" value={target} onChange={pick}
	hint="Choose where the bytecode runs."
	options={[
		{ value: "kern", label: "Kern VM" },
		{ value: "wasm", label: "WebAssembly" },
		{ value: "native", label: "Native AOT" },
	]} />`,
				render: () => <SelectDemo />,
			},
		],
		props: [
			{ name: "options", type: "{ value: string; label: string }[]", description: "Selectable entries." },
			{ name: "label", type: "string", description: "Field label." },
			{ name: "hint", type: "string", description: "Helper text." },
			{ name: "selectSize", type: '"sm" | "md"', default: '"md"', description: "Height of the control." },
		],
	},
	{
		slug: "checkbox",
		name: "Checkbox",
		description: "Custom-styled checkboxes with labels, descriptions and an indeterminate state.",
		category: "Inputs",
		tags: ["form", "toggle", "multi-select"],
		examples: [
			{
				id: "basic",
				title: "Checkbox list",
				description: "The native input stays in the DOM, so keyboard and forms work as expected.",
				code: `<Checkbox label="Run tests"
	description="Execute the full xUnit suite after building."
	checked={selected.includes("tests")}
	onChange={() => toggle("tests")} />`,
				render: () => <CheckboxDemo />,
			},
			{
				id: "indeterminate",
				title: "Indeterminate",
				description: "`indeterminate` shows a dash; keep `checked` as the real value for assistive tech.",
				code: `<Checkbox label="Everything" checked={all}
	indeterminate={some && !all} onChange={toggleAll} />`,
				render: () => <CheckboxIndeterminateDemo />,
			},
		],
		props: [
			{ name: "checked", type: "boolean", description: "Controlled checked state." },
			{ name: "onChange", type: "ChangeEventHandler", description: "Standard input change handler." },
			{ name: "label", type: "string", description: "Primary label." },
			{ name: "description", type: "string", description: "Secondary line under the label." },
			{ name: "indeterminate", type: "boolean", default: "false", description: "Renders a dash instead of a check." },
		],
	},
	{
		slug: "radio-group",
		name: "Radio group",
		description: "Mutually exclusive options with a card-like selected state.",
		category: "Inputs",
		tags: ["form", "choice", "single-select"],
		examples: [
			{
				id: "vertical",
				title: "Card options",
				description: "Descriptions help when the choice is not obvious from the label alone.",
				code: `<RadioGroup value={plan} onChange={setPlan}
	options={[
		{ value: "free", label: "Hobby", description: "For side projects." },
		{ value: "pro", label: "Pro", description: "Unlimited builds." },
	]} />`,
				render: () => <RadioDemo />,
			},
			{
				id: "horizontal",
				title: "Horizontal",
				description: "Set `orientation=\"horizontal\"` for compact size pickers.",
				code: `<RadioGroup orientation="horizontal" value={size}
	onChange={setSize}
	options={[{ value: "s", label: "S" }, …]} />`,
				render: () => <RadioHorizontalDemo />,
			},
		],
		props: [
			{ name: "options", type: "RadioOption[]", description: "Value, label, optional description and disabled flag." },
			{ name: "value", type: "string", description: "Selected option value." },
			{ name: "onChange", type: "(value: string) => void", description: "Called with the next value." },
			{ name: "orientation", type: '"vertical" | "horizontal"', default: '"vertical"', description: "Layout direction." },
		],
	},
	{
		slug: "switch",
		name: "Switch",
		description: "An instant on/off toggle with a springy knob and an optional description row.",
		category: "Inputs",
		tags: ["form", "toggle", "settings"],
		examples: [
			{
				id: "settings",
				title: "Settings list",
				description: "The whole row is the label area; the button keeps `role=\"switch\"`.",
				code: `<Switch label="Build on push" description="Compile every branch."
	checked={enabled.build} onCheckedChange={update("build")} />`,
				render: () => <SwitchDemo />,
			},
			{
				id: "sizes",
				title: "Sizes",
				description: "Two sizes, plus a disabled state.",
				code: `<Switch size="sm" checked={a} onCheckedChange={setA} />
<Switch checked={b} onCheckedChange={setB} />
<Switch checked={false} disabled onCheckedChange={() => {}} />`,
				render: () => <SwitchSizesDemo />,
			},
		],
		props: [
			{ name: "checked", type: "boolean", description: "On/off state." },
			{ name: "onCheckedChange", type: "(checked: boolean) => void", description: "Called with the next state." },
			{ name: "label", type: "string", description: "Label rendered next to the control." },
			{ name: "description", type: "string", description: "Secondary line under the label." },
			{ name: "size", type: '"sm" | "md"', default: '"md"', description: "Track and knob dimensions." },
		],
	},
	{
		slug: "slider",
		name: "Slider",
		description: "A range input with a filled track, animated knob and a live value label.",
		category: "Inputs",
		tags: ["form", "range", "number"],
		examples: [
			{
				id: "basic",
				title: "Values",
				description: "The current value is shown next to the label; the track fill follows it.",
				code: `<Slider label="Volume" value={volume} onChange={setVolume} suffix="%" />
<Slider label="Monthly budget" value={budget} min={0} max={200} step={5} suffix=" USD" />`,
				render: () => <SliderDemo />,
			},
			{
				id: "marks",
				title: "Steps",
				description: "Pair the slider with a caption row when the values need names.",
				code: `<Slider label="Density" value={value} onChange={setValue} min={0} max={4} />
<div className="flex justify-between text-[10px]">
	{["XS", "S", "M", "L", "XL"].map(…)}
</div>`,
				render: () => <SliderMarksDemo />,
			},
		],
		props: [
			{ name: "value", type: "number", description: "Current value." },
			{ name: "onChange", type: "(value: number) => void", description: "Called with the parsed numeric value." },
			{ name: "min / max", type: "number", default: "0 / 100", description: "Range bounds." },
			{ name: "step", type: "number", default: "1", description: "Increment between values." },
			{ name: "suffix", type: "string", default: '""', description: "Unit shown after the value." },
		],
	},
];
