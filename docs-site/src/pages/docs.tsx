import { useParams } from "react-router-dom";
import { DocsLayout } from "../components/docs/docs-layout";
import { docPages, docsBySlug } from "../content/docs";
import { NotFoundPage } from "./not-found";

export function DocsPage({ index = false }: { index?: boolean }) {
	const { slug } = useParams();
	const page = index ? docPages[0] : slug ? docsBySlug.get(slug) : docPages[0];

	if (!page) return <NotFoundPage />;

	return <DocsLayout page={page} />;
}
