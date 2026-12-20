import { useState } from 'react';
import { Check, ChevronDown, UserCog } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { getInitials } from '@/shared/lib/format';
import { ACTOR_MAX_LENGTH, PRESET_ACTORS, useActor } from '@/shared/state/actor-context';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Popover, PopoverContent, PopoverTrigger } from '@/shared/ui/popover';

export function ActorSwitcher() {
    const { actor, setActor } = useActor();
    const [open, setOpen] = useState(false);
    const [draft, setDraft] = useState(actor);

    const handleApply = (event: React.FormEvent) => {
        event.preventDefault();
        const trimmed = draft.trim();
        if (trimmed.length === 0 || trimmed.length > ACTOR_MAX_LENGTH) return;
        setActor(trimmed);
        setOpen(false);
    };

    return (
        <Popover
            open={open}
            onOpenChange={(isOpen) => {
                setOpen(isOpen);
                if (isOpen) setDraft(actor);
            }}
        >
            <PopoverTrigger asChild>
                <Button variant="secondary" size="md" className="gap-2 px-1.5 sm:px-2.5">
                    <span className="flex size-6 items-center justify-center rounded-full bg-[#18655e] text-[10px] font-bold text-white">
                        {getInitials(actor)}
                    </span>
                    <span className="hidden max-w-28 truncate text-xs font-medium sm:inline">{actor}</span>
                    <ChevronDown className="size-3.5 text-muted-foreground" aria-hidden="true" />
                </Button>
            </PopoverTrigger>
            <PopoverContent className="w-80 space-y-4">
                <div className="flex items-start gap-2.5">
                    <div className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-primary-soft text-primary">
                        <UserCog className="size-4" aria-hidden="true" />
                    </div>
                    <div>
                        <p className="text-sm font-semibold text-foreground">Your display name</p>
                        <p className="text-[11px] leading-snug text-muted-foreground">
                            This name appears next to changes you make in the vehicle history.
                        </p>
                    </div>
                </div>

                <form onSubmit={handleApply} className="flex items-center gap-2">
                    <Input
                        value={draft}
                        onChange={(event) => setDraft(event.target.value)}
                        maxLength={ACTOR_MAX_LENGTH}
                        placeholder="e.g. lan.nguyen"
                        className="h-8 text-xs"
                        aria-label="Custom actor name"
                    />
                    <Button
                        type="submit"
                        variant="primary"
                        size="sm"
                        disabled={draft.trim().length === 0 || draft.trim().length > ACTOR_MAX_LENGTH}
                    >
                        Set
                    </Button>
                </form>

                <div className="space-y-1">
                    <p className="text-[10px] font-semibold tracking-wider text-muted-foreground uppercase">
                        Quick switch
                    </p>
                    {PRESET_ACTORS.map((preset) => {
                        const active = actor === preset.id;
                        return (
                            <button
                                key={preset.id}
                                type="button"
                                onClick={() => {
                                    setActor(preset.id);
                                    setOpen(false);
                                }}
                                className={cn(
                                    'flex w-full items-center justify-between rounded-lg px-2.5 py-2 text-left text-xs transition-colors',
                                    active
                                        ? 'bg-primary-soft text-foreground'
                                        : 'text-foreground hover:bg-surface-muted',
                                )}
                            >
                                <div className="flex items-center gap-2.5">
                                    <span className="flex size-6 items-center justify-center rounded-full bg-surface-muted text-[10px] font-semibold text-muted-foreground">
                                        {getInitials(preset.id)}
                                    </span>
                                    <div>
                                        <p className="font-medium">{preset.id}</p>
                                        <p className="text-[10px] text-muted-foreground">{preset.role}</p>
                                    </div>
                                </div>
                                {active && <Check className="size-3.5 text-primary" aria-hidden="true" />}
                            </button>
                        );
                    })}
                </div>
            </PopoverContent>
        </Popover>
    );
}
