declare module "cs2/api" {
  export interface ValueBinding<T> { readonly __valueType?: T; }
  export function bindValue<T>(channel: string, name: string, defaultValue: T): ValueBinding<T>;
  export function useValue<T>(binding: ValueBinding<T>): T;
  export function trigger(channel: string, name: string, ...args: unknown[]): void;
}
declare module "cs2/ui" {
    import type { FC, ButtonHTMLAttributes, ReactNode, PropsWithChildren, ReactPortal } from "react";
  export const Button: FC<{ variant?: string; src?: string; onSelect?: () => void; children?: ReactNode }>;
  export const Tooltip: FC<{ tooltip: string; children?: ReactNode }>;
    export interface IPortal {
        ({ children }: PropsWithChildren): ReactPortal;
        usePortalContainer: () => HTMLElement;
        ContainerProvider: React.FC<{
            children: React.ReactElement;
        }>;
    }

    export const Portal: IPortal;
}
declare module "cs2/modding" {
  import type { ComponentType } from "react";
  export interface ModuleRegistry {
    registry: { get(path: string): unknown };
    append(location: string, component: ComponentType<any>): void;
  }
  export type ModRegistrar = (registry: ModuleRegistry) => void;
}
declare module "cs2/l10n" {
  export interface Localization { translate(id: string, fallback?: string | null): string | null; }
  export function useLocalization(): Localization;
}
declare module "*.module.scss" {
    export const panel: string;
    export const header: string;
    export const dragging: string;
    export const title: string;
    export const body: string;

    export const statusRow: string;
    export const statusLabel: string;
    export const warning: string;
    export const infoRow: string;
    export const value: string;
    export const alertStatus: string;
    export const actions: string;
}
declare module "*.svg" { const src: string; export default src; }
