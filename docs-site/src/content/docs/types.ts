import type { ComponentType } from "react";

export type DocToc = { id: string; label: string; level?: 2 | 3 };

export type DocMeta = {
	slug: string;
	title: string;
	description: string;
	eyebrow: string;
	toc: DocToc[];
};

export type DocPage = DocMeta & { Body: ComponentType };
